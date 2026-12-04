namespace Rabbithole.Domain.DTOs.Shared
{
    public class PlaylistSummaryItem
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public string? CoverArtId { get; set; }
        public required int SongCount { get; set; }
        public required int DurationSeconds { get; set; }
    }
}
