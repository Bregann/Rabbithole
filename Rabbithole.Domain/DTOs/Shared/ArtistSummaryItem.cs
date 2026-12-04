namespace Rabbithole.Domain.DTOs.Shared
{
    public class ArtistSummaryItem
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public string? CoverArtId { get; set; }
        public required int AlbumCount { get; set; }
    }
}
