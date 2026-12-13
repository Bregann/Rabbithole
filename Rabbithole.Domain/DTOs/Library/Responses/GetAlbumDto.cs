using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetAlbumDto
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string ArtistName { get; set; }
        public string? ArtistId { get; set; }
        public string? CoverArtId { get; set; }
        public int? Year { get; set; }
        public string? Genre { get; set; }

        /// <summary>Every genre the album is tagged with, so each can link to its genre page</summary>
        public string[] Genres { get; set; } = [];

        public required int SongCount { get; set; }
        public required int DurationSeconds { get; set; }
        public required bool IsFavourite { get; set; }
        public SongItem[] Songs { get; set; } = [];
    }
}
