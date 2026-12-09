namespace Rabbithole.Domain.DTOs.Shared
{
    public class PodcastEpisodeItem
    {
        /// <summary>The id the player uses for it, e.g. "episode-12", so it plays through the same endpoints as songs</summary>
        public required string Id { get; set; }

        public required int PodcastId { get; set; }
        public required string PodcastTitle { get; set; }
        public required string Title { get; set; }

        /// <summary>The start of the description, plain text</summary>
        public string? Summary { get; set; }

        public required DateTime PublishedAt { get; set; }

        /// <summary>0 when the feed doesn't say</summary>
        public required int DurationSeconds { get; set; }

        public string? CoverArtId { get; set; }
        public string? ContentType { get; set; }

        /// <summary>From the feed, when it numbers its seasons and episodes</summary>
        public int? SeasonNumber { get; set; }
        public int? EpisodeNumber { get; set; }

        /// <summary>Where this user got to; 0 when they haven't started it</summary>
        public required int PositionSeconds { get; set; }

        public required bool IsPlayed { get; set; }
    }
}
