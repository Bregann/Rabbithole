using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Podcasts
{
    /// <summary>Copies a podcast's feed into the database: its details, artwork and episodes</summary>
    public interface IPodcastFeedSyncService
    {
        /// <summary>The podcast's id, fetching the feed first when nobody has added it yet</summary>
        Task<Result<int>> AddFeed(string feedUrl);

        /// <summary>
        /// Fetches the feed again and adds new episodes. False when the feed has gone or stopped being a podcast feed;
        /// throws ExternalServiceException when its host can't be reached
        /// </summary>
        Task<bool> RefreshFeed(int podcastId);
    }
}
