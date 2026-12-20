namespace Rabbithole.Domain.DTOs.Shared
{
    public class PlaylistSummaryItem
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public string? CoverArtId { get; set; }
        public required int SongCount { get; set; }
        public required int DurationSeconds { get; set; }

        /// <summary>When it was made in Navidrome, for sorting by recently added</summary>
        public DateTime? CreatedAt { get; set; }

        /// <summary>
        /// When the user last started it in Rabbithole, for sorting by recently played. Null when it isn't among their
        /// recent plays (only the latest are kept)
        /// </summary>
        public DateTime? LastPlayedAt { get; set; }
    }
}
