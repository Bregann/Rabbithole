using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Playlists.Responses
{
    public class GetPlaylistDto
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public string? Comment { get; set; }
        public string? CoverArtId { get; set; }
        public required string OwnerName { get; set; }

        /// <summary>Only the owner can edit a playlist in Navidrome</summary>
        public required bool CanEdit { get; set; }

        public required int SongCount { get; set; }
        public required int DurationSeconds { get; set; }
        public SongItem[] Songs { get; set; } = [];
    }
}
