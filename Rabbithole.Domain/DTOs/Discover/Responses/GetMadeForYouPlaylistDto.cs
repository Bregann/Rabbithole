using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Discover.Responses
{
    public class GetMadeForYouPlaylistDto
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string Kind { get; set; }
        public string? Description { get; set; }
        public required DateTime CreatedAt { get; set; }

        /// <summary>Every song in ListenBrainz's order, each matched to the library where it can be</summary>
        public MadeForYouSongItem[] Songs { get; set; } = [];
    }

    public class MadeForYouSongItem
    {
        public required string Title { get; set; }
        public required string ArtistName { get; set; }
        public string? AlbumName { get; set; }
        public int? DurationSeconds { get; set; }

        /// <summary>The release's cover from the Cover Art Archive, for songs that aren't in the library</summary>
        public string? CoverUrl { get; set; }

        /// <summary>The library's copy of the song, or null when the library doesn't have it</summary>
        public SongItem? LibrarySong { get; set; }
    }
}
