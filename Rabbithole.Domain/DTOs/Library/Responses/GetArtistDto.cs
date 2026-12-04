using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetArtistDto
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public string? CoverArtId { get; set; }
        public required int AlbumCount { get; set; }
        public required bool IsFavourite { get; set; }

        /// <summary>The artist's most played songs in the library</summary>
        public SongItem[] PopularSongs { get; set; } = [];

        public AlbumSummaryItem[] Albums { get; set; } = [];
    }
}
