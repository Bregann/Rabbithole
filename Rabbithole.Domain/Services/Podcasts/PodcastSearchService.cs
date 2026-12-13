using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Podcasts.Responses;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Podcasts
{
    public class PodcastSearchService(AppDbContext context, IPodcastSearchClient podcastSearchClient, IUserContextHelper userContextHelper) : IPodcastSearchService
    {
        private const int MaxResults = 25;

        public async Task<Result<SearchPodcastsDto>> SearchPodcasts(string query)
        {
            var term = query.Trim();

            if (term.Length == 0)
            {
                return Result.Fail<SearchPodcastsDto>("Type something to search for");
            }

            var results = await podcastSearchClient.Search(term, MaxResults);

            if (results == null)
            {
                return Result.Fail<SearchPodcastsDto>("Podcast search isn't set up. Add a podcast by its feed link instead");
            }

            var found = results
                .Where(x => !string.IsNullOrWhiteSpace(x.FeedUrl) && !string.IsNullOrWhiteSpace(x.CollectionName))
                .Select(x => new { FeedUrl = PodcastSubscriptionService.NormaliseFeedUrl(x.FeedUrl!), Podcast = x })
                .Where(x => x.FeedUrl != null)
                .DistinctBy(x => x.FeedUrl)
                .ToArray();

            // Mark the ones already in Rabbithole, so the app can open them instead of adding them again
            var feedUrls = found.Select(x => x.FeedUrl!).ToArray();
            var userId = userContextHelper.GetUserId();
            var known = await context.PodcastFeeds
                .Where(x => feedUrls.Contains(x.FeedUrl))
                .Select(x => new { x.Id, x.FeedUrl, IsSubscribed = context.PodcastSubscriptions.Any(s => s.UserId == userId && s.PodcastFeedId == x.Id) })
                .ToDictionaryAsync(x => x.FeedUrl);

            return Result.Ok(new SearchPodcastsDto
            {
                Results = [.. found.Select(x => new PodcastSearchResultItem
                {
                    FeedUrl = x.FeedUrl!,
                    Title = x.Podcast.CollectionName!,
                    Author = x.Podcast.ArtistName,
                    ImageUrl = x.Podcast.ArtworkUrl600 ?? x.Podcast.ArtworkUrl100,
                    PodcastId = known.GetValueOrDefault(x.FeedUrl!)?.Id,
                    IsSubscribed = known.GetValueOrDefault(x.FeedUrl!)?.IsSubscribed ?? false
                })]
            });
        }
    }
}
