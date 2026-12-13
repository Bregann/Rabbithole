using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Audiobooks;
using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.DTOs.Audiobooks.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Audiobooks
{
    /// <summary>
    /// Uploads in chunks, so a book of a gigabyte or more gets past the proxy's request limit and a dropped connection only
    /// costs the chunk it was sending. Checking the files and adding the book is AudiobookUploadCompleteService's job
    /// </summary>
    public class AudiobookUploadService(AppDbContext context, IUserContextHelper userContextHelper, IAudiobookUploadStore audiobookUploadStore,
        TimeProvider timeProvider) : IAudiobookUploadService
    {
        public const int ChunkSizeBytes = 8 * 1024 * 1024;
        public const int MaxFiles = 500;
        public const long MaxAudioFileBytes = 4L * 1024 * 1024 * 1024;
        public const long MaxCoverBytes = 25L * 1024 * 1024;
        public const long MaxBookBytes = 20L * 1024 * 1024 * 1024;
        public const int MaxUploadsInProgress = 3;
        public const int MaxNameLength = 120;

        /// <summary>Room left on the disk after the book, so one upload can't fill it</summary>
        public const long FreeSpaceMarginBytes = 1024L * 1024 * 1024;

        public async Task<Result<StartAudiobookUploadDto>> StartUpload(StartAudiobookUploadRequest request)
        {
            if (!audiobookUploadStore.IsAvailable)
            {
                return Result.Fail<StartAudiobookUploadDto>("Audiobooks aren't set up. Add the AudiobooksPath setting first");
            }

            var title = request.Title.ToSafeFileName(MaxNameLength);
            var author = request.Author.ToSafeFileName(MaxNameLength);

            if (title == null || author == null)
            {
                return Result.Fail<StartAudiobookUploadDto>("Add the book's title and author");
            }

            var files = request.Files.Select((x, i) => new { Index = i, Name = x.FileName.ToSafeFileNameWithExtension(), x.FileName, x.SizeBytes }).ToArray();
            var problem = CheckFiles(files.Select(x => (x.Name, x.FileName, x.SizeBytes)).ToArray());

            if (problem != null)
            {
                return Result.Fail<StartAudiobookUploadDto>(problem);
            }

            var userId = userContextHelper.GetUserId();

            if (await context.AudiobookUploads.CountAsync(x => x.UserId == userId && x.CompletedAt == null) >= MaxUploadsInProgress)
            {
                return Result.Fail<StartAudiobookUploadDto>("Finish or cancel your other uploads first");
            }

            if (audiobookUploadStore.BookFolderExists(author, title))
            {
                return Result.ConflictFail<StartAudiobookUploadDto>($"There's already a book called {title} by {author}");
            }

            var totalBytes = files.Sum(x => x.SizeBytes);

            if (audiobookUploadStore.FreeSpaceBytes() < totalBytes + FreeSpaceMarginBytes)
            {
                return Result.Fail<StartAudiobookUploadDto>("There isn't enough space on the server for this book");
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var upload = new AudiobookUpload
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Title = title,
                Author = author,
                CreatedAt = now,
                UpdatedAt = now,
                Files = [.. files.Select(x => new AudiobookUploadFile
                {
                    Index = x.Index,
                    FileName = x.Name!,
                    SizeBytes = x.SizeBytes,
                    IsCover = x.Name!.IsImageFile()
                })]
            };

            context.AudiobookUploads.Add(upload);
            await context.SaveChangesAsync();
            audiobookUploadStore.CreateStaging(upload.Id);

            Log.Information($"[Audiobooks] {userContextHelper.GetUsername()} started uploading {title} by {author}: {files.Length} files, {totalBytes} bytes");
            return Result.Ok(new StartAudiobookUploadDto { UploadId = upload.Id, ChunkSizeBytes = ChunkSizeBytes });
        }

        public async Task<Result<UploadAudiobookChunkDto>> UploadChunk(UploadAudiobookChunkRequest request, Stream chunk)
        {
            var userId = userContextHelper.GetUserId();
            var file = await context.AudiobookUploadFiles
                .Where(x => x.AudiobookUploadId == request.UploadId && x.Index == request.FileIndex && x.AudiobookUpload.UserId == userId && x.AudiobookUpload.CompletedAt == null)
                .Select(x => new { x.Id, x.FileName, x.SizeBytes, x.ReceivedBytes })
                .FirstOrDefaultAsync();

            if (file == null)
            {
                return Result.NotFoundFail<UploadAudiobookChunkDto>("Upload not found");
            }

            // Chunks go in order: a repeat or a gap means the app lost track, and it carries on from what's arrived
            if (request.Offset != file.ReceivedBytes)
            {
                return Result.ConflictFail<UploadAudiobookChunkDto>($"Expected the chunk starting at {file.ReceivedBytes}");
            }

            var remaining = file.SizeBytes - file.ReceivedBytes;
            var staged = new StagedUploadFile { Index = request.FileIndex, FileName = file.FileName };
            var written = await audiobookUploadStore.WriteChunk(request.UploadId, staged, request.Offset, chunk, Math.Min(remaining, ChunkSizeBytes));

            if (written > remaining)
            {
                return Result.Fail<UploadAudiobookChunkDto>("That's more than the file's size");
            }

            if (written > ChunkSizeBytes)
            {
                return Result.Fail<UploadAudiobookChunkDto>("That chunk is too big");
            }

            var received = file.ReceivedBytes + written;
            var now = timeProvider.GetUtcNow().UtcDateTime;
            await context.AudiobookUploadFiles.Where(x => x.Id == file.Id).ExecuteUpdateAsync(x => x.SetProperty(f => f.ReceivedBytes, received));
            await context.AudiobookUploads.Where(x => x.Id == request.UploadId).ExecuteUpdateAsync(x => x.SetProperty(u => u.UpdatedAt, now));

            return Result.Ok(new UploadAudiobookChunkDto { ReceivedBytes = received });
        }

        public async Task<Result<GetAudiobookUploadDto>> GetUpload(Guid uploadId)
        {
            var userId = userContextHelper.GetUserId();
            var upload = await context.AudiobookUploads
                .Where(x => x.Id == uploadId && x.UserId == userId && x.CompletedAt == null)
                .Select(x => new GetAudiobookUploadDto
                {
                    UploadId = x.Id,
                    Title = x.Title,
                    Author = x.Author,
                    Files = x.Files.OrderBy(f => f.Index).Select(f => new AudiobookUploadFileItem
                    {
                        Index = f.Index,
                        FileName = f.FileName,
                        SizeBytes = f.SizeBytes,
                        ReceivedBytes = f.ReceivedBytes
                    }).ToArray()
                })
                .FirstOrDefaultAsync();

            return upload == null ? Result.NotFoundFail<GetAudiobookUploadDto>("Upload not found") : Result.Ok(upload);
        }

        public async Task<Result> CancelUpload(CancelAudiobookUploadRequest request)
        {
            var userId = userContextHelper.GetUserId();
            var removed = await context.AudiobookUploads.Where(x => x.Id == request.UploadId && x.UserId == userId && x.CompletedAt == null).ExecuteDeleteAsync();

            if (removed == 0)
            {
                return Result.NotFoundFail("Upload not found");
            }

            audiobookUploadStore.DeleteStaging(request.UploadId);
            return Result.Ok();
        }

        /// <summary>What's wrong with the files, in words to show; null when they'll do</summary>
        private static string? CheckFiles((string? Name, string Original, long SizeBytes)[] files)
        {
            if (files.Length == 0)
            {
                return "Add the book's audio files";
            }

            if (files.Length > MaxFiles)
            {
                return $"A book can have at most {MaxFiles} files";
            }

            foreach (var (name, original, size) in files)
            {
                if (name == null || (!name.IsAudioFile() && !name.IsImageFile()))
                {
                    return $"{original} isn't an audio file or a cover image";
                }

                if (size <= 0)
                {
                    return $"{original} is empty";
                }

                if (size > (name.IsImageFile() ? MaxCoverBytes : MaxAudioFileBytes))
                {
                    return $"{original} is too big";
                }
            }

            if (!files.Any(x => x.Name!.IsAudioFile()))
            {
                return "Add the book's audio files";
            }

            if (files.Count(x => x.Name!.IsImageFile()) > 1)
            {
                return "Add at most one cover image";
            }

            if (files.Select(x => x.Name!.ToLowerInvariant()).Distinct().Count() < files.Length)
            {
                return "Two files have the same name";
            }

            return files.Sum(x => x.SizeBytes) > MaxBookBytes ? "That book is too big to upload" : null;
        }
    }
}
