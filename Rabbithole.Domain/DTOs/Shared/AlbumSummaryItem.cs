namespace Rabbithole.Domain.DTOs.Shared
{
    public class AlbumSummaryItem
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string ArtistName { get; set; }
        public string? ArtistId { get; set; }
        public string? CoverArtId { get; set; }
        public int? Year { get; set; }
        public required int SongCount { get; set; }
    }
}
