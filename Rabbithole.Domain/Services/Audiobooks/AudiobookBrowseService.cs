using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Audiobooks.Responses;
using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Audiobooks
{
    public class AudiobookBrowseService(AppDbContext context, IUserContextHelper userContextHelper, IAudiobookPathHelper audiobookPathHelper,
        IBackgroundJobClient backgroundJobClient) : IAudiobookBrowseService
    {
        public async Task<GetAudiobooksDto> GetAudiobooks()
        {
            var userId = userContextHelper.GetUserId();

            var books = await context.Audiobooks
                .OrderBy(x => x.Author)
                .ThenBy(x => x.Title)
                .Select(x => new
                {
                    x.Id,
                    x.Title,
                    x.Author,
                    x.DurationSeconds,
                    HasCover = context.AudiobookCovers.Any(c => c.AudiobookId == x.Id),
                    FileDurations = x.Files.OrderBy(f => f.Index).Select(f => f.DurationSeconds).ToArray(),
                    Progress = context.AudiobookProgress
                        .Where(p => p.UserId == userId && p.AudiobookId == x.Id)
                        .Select(p => new { p.FileIndex, p.PositionSeconds, p.IsFinished, p.UpdatedAt })
                        .FirstOrDefault()
                })
                .ToArrayAsync();

            var items = books.Select(x => new
            {
                Item = new AudiobookSummaryItem
                {
                    Id = x.Id,
                    Title = x.Title,
                    Author = x.Author,
                    CoverArtId = x.HasCover ? x.Id.ToAudiobookCoverArtId() : null,
                    DurationSeconds = x.DurationSeconds,
                    ListenedSeconds = x.Progress == null ? 0 : ListenedSeconds(x.FileDurations, x.Progress.FileIndex, x.Progress.PositionSeconds, x.Progress.IsFinished),
                    IsFinished = x.Progress?.IsFinished ?? false
                },
                UpdatedAt = x.Progress?.UpdatedAt
            }).ToArray();

            return new GetAudiobooksDto
            {
                IsEnabled = audiobookPathHelper.GetRootPath() != null,
                InProgress = items
                    .Where(x => x.UpdatedAt != null && !x.Item.IsFinished && x.Item.ListenedSeconds > 0)
                    .OrderByDescending(x => x.UpdatedAt)
                    .Select(x => x.Item)
                    .ToArray(),
                Audiobooks = items.Select(x => x.Item).ToArray()
            };
        }

        public async Task<Result<GetAudiobookDto>> GetAudiobook(int audiobookId)
        {
            var userId = userContextHelper.GetUserId();

            var book = await context.Audiobooks
                .Where(x => x.Id == audiobookId)
                .Select(x => new
                {
                    x.Id,
                    x.Title,
                    x.Author,
                    x.Narrator,
                    x.Description,
                    x.Year,
                    x.DurationSeconds,
                    HasCover = context.AudiobookCovers.Any(c => c.AudiobookId == x.Id),
                    Files = x.Files.OrderBy(f => f.Index).Select(f => new { f.Id, f.Title, f.DurationSeconds, f.ContentType }).ToArray(),
                    Chapters = x.Chapters.OrderBy(c => c.Index).Select(c => new { c.Title, c.FileIndex, c.StartSeconds, c.DurationSeconds }).ToArray(),
                    Progress = context.AudiobookProgress
                        .Where(p => p.UserId == userId && p.AudiobookId == x.Id)
                        .Select(p => new { p.FileIndex, p.PositionSeconds, p.IsFinished })
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync();

            if (book == null)
            {
                return Result.NotFoundFail<GetAudiobookDto>("Audiobook not found");
            }

            var coverArtId = book.HasCover ? book.Id.ToAudiobookCoverArtId() : null;
            var parts = book.Files.Select((f, i) => new SongItem
            {
                Kind = MediaKind.AudiobookPart,
                Id = f.Id.ToAudiobookPartMediaId(),
                Title = f.Title,
                ArtistName = book.Author ?? "Unknown author",
                AlbumName = book.Title,
                AudiobookId = book.Id,
                CoverArtId = coverArtId,
                ContentType = f.ContentType,
                DurationSeconds = f.DurationSeconds,
                TrackNumber = i + 1,
                IsFavourite = false,
                PlayCount = 0
            }).ToArray();

            var fileDurations = book.Files.Select(f => f.DurationSeconds).ToArray();
            var resuming = book.Progress is { IsFinished: false } && parts.Length > 0
                && (book.Progress.FileIndex > 0 || book.Progress.PositionSeconds > 0);
            var resumeIndex = resuming ? Math.Min(book.Progress!.FileIndex, parts.Length - 1) : 0;

            return Result.Ok(new GetAudiobookDto
            {
                Id = book.Id,
                Title = book.Title,
                Author = book.Author,
                Narrator = book.Narrator,
                Description = book.Description,
                Year = book.Year,
                CoverArtId = coverArtId,
                DurationSeconds = book.DurationSeconds,
                ListenedSeconds = book.Progress == null ? 0 : ListenedSeconds(fileDurations, book.Progress.FileIndex, book.Progress.PositionSeconds, book.Progress.IsFinished),
                IsFinished = book.Progress?.IsFinished ?? false,
                ResumePartId = resuming ? parts[resumeIndex].Id : null,
                ResumePositionSeconds = resuming ? book.Progress!.PositionSeconds : 0,
                Parts = parts,
                Chapters = book.Chapters
                    .Where(c => c.FileIndex < parts.Length)
                    .Select(c => new AudiobookChapterItem
                    {
                        Title = c.Title,
                        PartId = parts[c.FileIndex].Id,
                        StartSeconds = (int)Math.Floor(c.StartSeconds),
                        BookStartSeconds = fileDurations.Take(c.FileIndex).Sum() + (int)Math.Floor(c.StartSeconds),
                        DurationSeconds = (int)Math.Round(c.DurationSeconds)
                    })
                    .ToArray()
            });
        }

        public Result RequestScan()
        {
            if (audiobookPathHelper.GetRootPath() == null)
            {
                return Result.Fail("Audiobooks aren't set up. Add the AudiobooksPath setting first");
            }

            backgroundJobClient.Enqueue<IAudiobookScanService>(service => service.ScanLibrary());
            return Result.Ok();
        }

        /// <summary>The parts before the current one, plus the place in it; the whole book once finished</summary>
        private static int ListenedSeconds(int[] fileDurations, int fileIndex, int positionSeconds, bool isFinished) =>
            isFinished ? fileDurations.Sum() : fileDurations.Take(fileIndex).Sum() + positionSeconds;
    }
}
