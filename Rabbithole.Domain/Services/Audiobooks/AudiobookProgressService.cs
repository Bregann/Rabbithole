using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Audiobooks
{
    public class AudiobookProgressService(AppDbContext context, IUserContextHelper userContextHelper, TimeProvider timeProvider) : IAudiobookProgressService
    {
        /// <summary>Close enough to the end of the last part to count as finished: the last bit is usually credits</summary>
        public const int FinishedWithinSeconds = 30;

        /// <summary>
        /// Saves the place in the book. Reaching the end of the last part finishes it; listening again to a finished book
        /// starts it over, so its place is saved as usual. A place reached earlier than the saved one is ignored
        /// </summary>
        public async Task<Result> SaveProgress(SaveAudiobookProgressRequest request)
        {
            if (!request.PartId.TryGetAudiobookPartId(out var fileId))
            {
                return Result.NotFoundFail("Audiobook not found");
            }

            var file = await context.AudiobookFiles
                .Where(x => x.Id == fileId)
                .Select(x => new
                {
                    x.AudiobookId,
                    x.Index,
                    x.DurationSeconds,
                    IsLast = !context.AudiobookFiles.Any(f => f.AudiobookId == x.AudiobookId && f.Index > x.Index)
                })
                .FirstOrDefaultAsync();

            if (file == null)
            {
                return Result.NotFoundFail("Audiobook not found");
            }

            var position = Math.Max(0, request.PositionSeconds);
            var finished = file.IsLast && file.DurationSeconds > 0 && position >= file.DurationSeconds - FinishedWithinSeconds;
            var listenedAt = request.ListenedAt.ToListenedAt(timeProvider.GetUtcNow().UtcDateTime);
            var progress = await GetOrAddProgress(file.AudiobookId);

            // A place kept offline that's older than the one saved since (on another device) would move the book back
            if (progress.Id != 0 && progress.UpdatedAt > listenedAt)
            {
                return Result.Ok();
            }

            progress.FileIndex = finished ? 0 : file.Index;
            progress.PositionSeconds = finished ? 0 : position;
            progress.IsFinished = finished;
            progress.UpdatedAt = listenedAt;
            await context.SaveChangesAsync();

            return Result.Ok();
        }

        /// <summary>Either way the book starts from the beginning next time</summary>
        public async Task<Result> SetFinished(SetAudiobookFinishedRequest request)
        {
            if (!await context.Audiobooks.AnyAsync(x => x.Id == request.AudiobookId))
            {
                return Result.NotFoundFail("Audiobook not found");
            }

            var progress = await GetOrAddProgress(request.AudiobookId);
            progress.IsFinished = request.IsFinished;
            progress.FileIndex = 0;
            progress.PositionSeconds = 0;
            progress.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
            await context.SaveChangesAsync();

            return Result.Ok();
        }

        private async Task<AudiobookProgress> GetOrAddProgress(int audiobookId)
        {
            var userId = userContextHelper.GetUserId();
            var progress = await context.AudiobookProgress.FirstOrDefaultAsync(x => x.UserId == userId && x.AudiobookId == audiobookId);

            if (progress != null)
            {
                return progress;
            }

            progress = new AudiobookProgress { UserId = userId, AudiobookId = audiobookId };
            await context.AudiobookProgress.AddAsync(progress);
            return progress;
        }
    }
}
