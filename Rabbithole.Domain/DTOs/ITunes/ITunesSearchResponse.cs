namespace Rabbithole.Domain.DTOs.ITunes
{
    /// <summary>Apple's podcast directory search (/search?media=podcast), the parts Rabbithole reads</summary>
    public class ITunesSearchResponse
    {
        public int ResultCount { get; set; }
        public ITunesPodcast[] Results { get; set; } = [];
    }

    public class ITunesPodcast
    {
        public long CollectionId { get; set; }
        public string? CollectionName { get; set; }
        public string? ArtistName { get; set; }

        /// <summary>Some directory entries have none; those can't be subscribed to</summary>
        public string? FeedUrl { get; set; }

        public string? ArtworkUrl600 { get; set; }
        public string? ArtworkUrl100 { get; set; }
    }
}
