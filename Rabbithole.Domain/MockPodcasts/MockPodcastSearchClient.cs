using Rabbithole.Domain.DTOs.ITunes;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;

namespace Rabbithole.Domain.MockPodcasts
{
    /// <summary>DEBUG-only podcast directory: finds the mock podcasts by title or author ("podcast" finds them all)</summary>
    public class MockPodcastSearchClient : IPodcastSearchClient
    {
        public bool IsEnabled => true;

        public Task<ITunesPodcast[]?> Search(string term, int limit)
        {
            var matches = MockPodcastData.Podcasts
                .Where(x => term.Contains("podcast", StringComparison.OrdinalIgnoreCase)
                    || x.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || x.Author.Contains(term, StringComparison.OrdinalIgnoreCase))
                .Take(limit)
                .Select((x, i) => new ITunesPodcast
                {
                    CollectionId = 1000 + i,
                    CollectionName = x.Title,
                    ArtistName = x.Author,
                    FeedUrl = x.FeedUrl,
                    ArtworkUrl600 = null
                });

            return Task.FromResult<ITunesPodcast[]?>([.. matches]);
        }
    }
}
