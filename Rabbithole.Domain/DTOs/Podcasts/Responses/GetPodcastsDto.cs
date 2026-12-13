using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Podcasts.Responses
{
    public class GetPodcastsDto
    {
        /// <summary>False until the PodcastSearchUrl setting is added: podcasts can then only be added by their feed link</summary>
        public required bool CanSearch { get; set; }

        public PodcastSummaryItem[] Podcasts { get; set; } = [];

        /// <summary>Started and not finished, most recently listened first</summary>
        public PodcastEpisodeItem[] InProgress { get; set; } = [];

        /// <summary>The newest unplayed episodes across the user's podcasts</summary>
        public PodcastEpisodeItem[] Latest { get; set; } = [];
    }

    public class PodcastSummaryItem
    {
        public required int Id { get; set; }
        public required string Title { get; set; }
        public string? Author { get; set; }
        public string? CoverArtId { get; set; }
        public required int UnplayedCount { get; set; }
        public DateTime? LatestEpisodeAt { get; set; }
    }
}
