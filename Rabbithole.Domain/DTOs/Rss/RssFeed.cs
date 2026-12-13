namespace Rabbithole.Domain.DTOs.Rss
{
    /// <summary>A podcast's RSS feed, read by PodcastFeedParser. Text is plain (HTML stripped)</summary>
    public class RssFeed
    {
        public string Title { get; set; } = "";
        public string? Author { get; set; }
        public string? Description { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? ImageUrl { get; set; }
        public RssEpisode[] Episodes { get; set; } = [];
    }

    public class RssEpisode
    {
        /// <summary>The item's guid, or its audio URL when it has none</summary>
        public string Guid { get; set; } = "";
        public string Title { get; set; } = "";
        public string? Description { get; set; }

        /// <summary>Null when the feed has no date, or one that can't be read</summary>
        public DateTime? PublishedAt { get; set; }

        /// <summary>0 when the feed doesn't say</summary>
        public int DurationSeconds { get; set; }

        public string AudioUrl { get; set; } = "";
        public string? ContentType { get; set; }

        /// <summary>itunes:season and itunes:episode; null when the feed doesn't number them</summary>
        public int? SeasonNumber { get; set; }
        public int? EpisodeNumber { get; set; }
    }
}
