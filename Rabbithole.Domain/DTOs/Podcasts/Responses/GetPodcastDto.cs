using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Podcasts.Responses
{
    public class GetPodcastDto
    {
        public required int Id { get; set; }

        /// <summary>Following goes by the feed's link, so a podcast someone else follows can be followed from its page</summary>
        public required string FeedUrl { get; set; }

        public required string Title { get; set; }
        public string? Author { get; set; }
        public string? Description { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? CoverArtId { get; set; }
        public required bool IsSubscribed { get; set; }
        public required DateTime LastRefreshedAt { get; set; }

        /// <summary>Newest first</summary>
        public PodcastEpisodeItem[] Episodes { get; set; } = [];
    }
}
