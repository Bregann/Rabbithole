using Rabbithole.Domain.DTOs.Rss;

namespace Rabbithole.Domain.Interfaces.Helpers.Podcasts
{
    public interface IPodcastFeedParser
    {
        /// <summary>Null when the document isn't an RSS feed</summary>
        RssFeed? Parse(string xml);
    }
}
