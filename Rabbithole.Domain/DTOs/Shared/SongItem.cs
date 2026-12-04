namespace Rabbithole.Domain.DTOs.Shared
{
    public class SongItem
    {
        public required string Id { get; set; }
        public required string Title { get; set; }
        public required string ArtistName { get; set; }
        public string? ArtistId { get; set; }
        public required string AlbumName { get; set; }
        public string? AlbumId { get; set; }
        public string? CoverArtId { get; set; }
        public required int DurationSeconds { get; set; }
        public int? TrackNumber { get; set; }
        public required bool IsFavourite { get; set; }
        public required int PlayCount { get; set; }
    }
}
