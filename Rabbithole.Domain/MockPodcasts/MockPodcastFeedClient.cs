using Rabbithole.Domain.DTOs.Rss;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;

namespace Rabbithole.Domain.MockPodcasts
{
    /// <summary>
    /// DEBUG-only stand-in for podcast feeds, used alongside the mock Navidrome. Knows the feeds in MockPodcastData; any
    /// other link isn't a podcast. Episodes come out a week apart, newest first, ending today
    /// </summary>
    public class MockPodcastFeedClient(TimeProvider timeProvider) : IPodcastFeedClient
    {
        public Task<RssFeed?> GetFeed(string feedUrl)
        {
            var podcast = MockPodcastData.FindByFeedUrl(feedUrl);

            if (podcast == null)
            {
                return Task.FromResult<RssFeed?>(null);
            }

            var today = timeProvider.GetUtcNow().UtcDateTime.Date.AddHours(6);
            var count = podcast.EpisodeTitles.Length;

            return Task.FromResult<RssFeed?>(new RssFeed
            {
                Title = podcast.Title,
                Author = podcast.Author,
                Description = podcast.Description,
                WebsiteUrl = $"{MockPodcastData.FeedHost}/{podcast.Slug}",
                ImageUrl = podcast.ImageUrl,
                Episodes = [.. podcast.EpisodeTitles.Select((title, i) =>
                {
                    var number = count - i;
                    return new RssEpisode
                    {
                        Guid = $"{podcast.Slug}-{number}",
                        Title = $"{number}. {title}",
                        Description = $"Episode {number} of {podcast.Title}. {podcast.Description} This one is all about \"{title.ToLowerInvariant()}\".",
                        PublishedAt = today.AddDays(-7 * i - (podcast.Slug.Length % 5)),
                        DurationSeconds = MockPodcastData.EpisodeSeconds(podcast.Slug, number),
                        AudioUrl = podcast.AudioUrl(number),
                        ContentType = "audio/wav",
                        // Kitchen Table doesn't number its episodes, so the page's episode sort can be seen missing
                        EpisodeNumber = podcast.Slug == "kitchen-table" ? null : number
                    };
                })]
            });
        }
    }
}
