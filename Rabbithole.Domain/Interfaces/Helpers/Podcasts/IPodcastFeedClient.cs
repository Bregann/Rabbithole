using Rabbithole.Domain.DTOs.Rss;

namespace Rabbithole.Domain.Interfaces.Helpers.Podcasts
{
    public interface IPodcastFeedClient
    {
        /// <summary>
        /// Null when there's nothing at the link or it isn't a podcast feed. Throws ExternalServiceException when the
        /// host can't be reached or fails
        /// </summary>
        Task<RssFeed?> GetFeed(string feedUrl);
    }
}
