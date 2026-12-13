using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Podcasts
{
    public class PodcastRefreshService(AppDbContext context, IPodcastFeedSyncService podcastFeedSyncService) : IPodcastRefreshService
    {
        /// <summary>One feed failing (its host down for an hour) mustn't stop the rest, and it's simply tried again next hour</summary>
        public async Task RefreshAllFeeds()
        {
            var podcastIds = await context.PodcastFeeds
                .Where(x => context.PodcastSubscriptions.Any(s => s.PodcastFeedId == x.Id))
                .Select(x => x.Id)
                .ToArrayAsync();

            foreach (var podcastId in podcastIds)
            {
                try
                {
                    await podcastFeedSyncService.RefreshFeed(podcastId);
                }
                catch (ExternalServiceException ex)
                {
                    Log.Warning($"[Podcasts] Couldn't refresh podcast {podcastId}: {ex.Message}");
                }
            }

            Log.Information($"[Podcasts] Refreshed {podcastIds.Length} podcasts");
        }

        public async Task<Result> RefreshPodcast(RefreshPodcastRequest request)
        {
            if (!await context.PodcastFeeds.AnyAsync(x => x.Id == request.PodcastId))
            {
                return Result.NotFoundFail("Podcast not found");
            }

            try
            {
                return await podcastFeedSyncService.RefreshFeed(request.PodcastId)
                    ? Result.Ok()
                    : Result.Fail("This podcast's feed has gone, so there's nothing new to fetch");
            }
            catch (ExternalServiceException)
            {
                return Result.Fail("Couldn't reach this podcast's host. Try again later");
            }
        }
    }
}
