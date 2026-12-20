using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Podcasts
{
    public class PodcastProgressService(AppDbContext context, IUserContextHelper userContextHelper, TimeProvider timeProvider) : IPodcastProgressService
    {
        /// <summary>Close enough to the end to count as finished: the last bit is usually credits or an advert</summary>
        public const int FinishedWithinSeconds = 30;

        public async Task<Result> SaveEpisodeProgress(SaveEpisodeProgressRequest request)
        {
            var episode = await FindEpisode(request.EpisodeId);

            if (episode == null)
            {
                return Result.NotFoundFail("Episode not found");
            }

            var position = Math.Max(0, request.PositionSeconds);
            var finished = episode.DurationSeconds > 0 && position >= episode.DurationSeconds - FinishedWithinSeconds;
            var listenedAt = request.ListenedAt.ToListenedAt(timeProvider.GetUtcNow().UtcDateTime);
            var progress = await GetOrAddProgress(episode.Id);

            // A place kept offline that's older than the one saved since (on another device) would move the episode back
            if (progress.Id != 0 && progress.UpdatedAt > listenedAt)
            {
                return Result.Ok();
            }

            progress.PositionSeconds = finished ? 0 : position;
            // Listening again to a finished episode doesn't make it unplayed; only marking it does
            progress.IsPlayed = progress.IsPlayed || finished;
            progress.UpdatedAt = listenedAt;
            await context.SaveChangesAsync();

            return Result.Ok();
        }

        /// <summary>Either way the episode starts from the beginning next time</summary>
        public async Task<Result> SetEpisodePlayed(SetEpisodePlayedRequest request)
        {
            var episode = await FindEpisode(request.EpisodeId);

            if (episode == null)
            {
                return Result.NotFoundFail("Episode not found");
            }

            var progress = await GetOrAddProgress(episode.Id);
            progress.IsPlayed = request.IsPlayed;
            progress.PositionSeconds = 0;
            progress.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
            await context.SaveChangesAsync();

            return Result.Ok();
        }

        private async Task<PodcastEpisode?> FindEpisode(string mediaId)
        {
            return mediaId.TryGetEpisodeId(out var episodeId)
                ? await context.PodcastEpisodes.FirstOrDefaultAsync(x => x.Id == episodeId)
                : null;
        }

        private async Task<PodcastEpisodeProgress> GetOrAddProgress(int episodeId)
        {
            var userId = userContextHelper.GetUserId();
            var progress = await context.PodcastEpisodeProgress.FirstOrDefaultAsync(x => x.UserId == userId && x.PodcastEpisodeId == episodeId);

            if (progress == null)
            {
                progress = new PodcastEpisodeProgress { UserId = userId, PodcastEpisodeId = episodeId };
                context.PodcastEpisodeProgress.Add(progress);
            }

            return progress;
        }
    }
}
