namespace Rabbithole.Domain.DTOs.WrapUp
{
    /// <summary>A listen as the wrap-up reads it from the history</summary>
    public class ListenRecord
    {
        public required DateTime ListenedAt { get; init; }
        public required string Title { get; init; }
        public required string ArtistName { get; init; }
        public string? AlbumName { get; init; }
        public int? DurationSeconds { get; init; }
        public string? SongId { get; init; }
        public string? AlbumId { get; init; }
        public string? ArtistId { get; init; }
        public string? RecordingMbid { get; init; }
    }
}
