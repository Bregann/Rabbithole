using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Audiobooks;
using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.DTOs.Audiobooks.Responses;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Audiobooks
{
    /// <summary>
    /// Finishes an upload: every file is read to check it's really audio (or, for the cover, an image), then the book is
    /// moved into Author/Title and scanned so it's in the library straight away. A file that fails the check discards the
    /// whole upload, since a book with a part missing isn't one anybody wants
    /// </summary>
    public class AudiobookUploadCompleteService(AppDbContext context, IUserContextHelper userContextHelper, IAudiobookUploadStore audiobookUploadStore,
        IAudiobookUploadVerifier audiobookUploadVerifier, IAudiobookScanService audiobookScanService, TimeProvider timeProvider) : IAudiobookUploadCompleteService
    {
        public async Task<Result<CompleteAudiobookUploadDto>> CompleteUpload(CompleteAudiobookUploadRequest request)
        {
            var userId = userContextHelper.GetUserId();
            var upload = await context.AudiobookUploads
                .Where(x => x.Id == request.UploadId && x.UserId == userId && x.CompletedAt == null)
                .Select(x => new
                {
                    x.Title,
                    x.Author,
                    Files = x.Files.OrderBy(f => f.Index).Select(f => new { f.Index, f.FileName, f.SizeBytes, f.ReceivedBytes, f.IsCover }).ToArray()
                })
                .FirstOrDefaultAsync();

            if (upload == null)
            {
                return Result.NotFoundFail<CompleteAudiobookUploadDto>("Upload not found");
            }

            if (upload.Files.Any(x => x.ReceivedBytes < x.SizeBytes))
            {
                return Result.Fail<CompleteAudiobookUploadDto>("Not every file has finished uploading");
            }

            var staged = upload.Files.Select(x => new StagedUploadFile { Index = x.Index, FileName = x.FileName }).ToArray();

            foreach (var file in upload.Files)
            {
                var path = audiobookUploadStore.StagedFilePath(request.UploadId, new StagedUploadFile { Index = file.Index, FileName = file.FileName });
                var valid = file.IsCover ? audiobookUploadVerifier.IsImage(path) : audiobookUploadVerifier.IsAudio(path);

                if (!valid)
                {
                    await Discard(request.UploadId);
                    Log.Warning($"[Audiobooks] Discarded the upload of {upload.Title}: {file.FileName} isn't {(file.IsCover ? "an image" : "audio")}");
                    return Result.Fail<CompleteAudiobookUploadDto>(file.IsCover
                        ? $"{file.FileName} isn't an image we can read, so the upload was discarded"
                        : $"{file.FileName} isn't audio we can play, so the upload was discarded");
                }
            }

            // Someone else may have added the same book while this one was uploading
            if (audiobookUploadStore.BookFolderExists(upload.Author, upload.Title))
            {
                await Discard(request.UploadId);
                return Result.ConflictFail<CompleteAudiobookUploadDto>($"There's already a book called {upload.Title} by {upload.Author}");
            }

            var folderPath = audiobookUploadStore.MoveIntoLibrary(request.UploadId, upload.Author, upload.Title, staged);
            var now = timeProvider.GetUtcNow().UtcDateTime;
            await context.AudiobookUploads.Where(x => x.Id == request.UploadId).ExecuteUpdateAsync(x => x
                .SetProperty(u => u.CompletedAt, now)
                .SetProperty(u => u.UpdatedAt, now)
                .SetProperty(u => u.FolderPath, folderPath));

            Log.Information($"[Audiobooks] {userContextHelper.GetUsername()} uploaded {upload.Title} by {upload.Author} to {folderPath}");

            // An unchanged library scans in moments, since only new and changed books are read
            await audiobookScanService.ScanLibrary();
            var audiobookId = await context.Audiobooks.Where(x => x.FolderPath == folderPath).Select(x => (int?)x.Id).FirstOrDefaultAsync();

            return Result.Ok(new CompleteAudiobookUploadDto { AudiobookId = audiobookId });
        }

        private async Task Discard(Guid uploadId)
        {
            await context.AudiobookUploads.Where(x => x.Id == uploadId).ExecuteDeleteAsync();
            audiobookUploadStore.DeleteStaging(uploadId);
        }
    }
}
