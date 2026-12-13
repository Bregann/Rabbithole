namespace Rabbithole.Domain.DTOs.Podcasts.Responses
{
    public class SearchPodcastsDto
    {
        public PodcastSearchResultItem[] Results { get; set; } = [];
    }

    public class PodcastSearchResultItem
    {
        public required string FeedUrl { get; set; }
        public required string Title { get; set; }
        public string? Author { get; set; }

        /// <summary>The directory's own artwork link; the app loads it directly, since the podcast isn't in Rabbithole yet</summary>
        public string? ImageUrl { get; set; }

        /// <summary>Set when someone in the household already follows it, so the app can open it</summary>
        public int? PodcastId { get; set; }

        public required bool IsSubscribed { get; set; }
    }
}
