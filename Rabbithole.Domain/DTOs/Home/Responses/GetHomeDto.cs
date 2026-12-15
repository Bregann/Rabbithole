using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Home.Responses
{
    public class GetHomeDto
    {
        public required HomeStatsItem Stats { get; set; }
        public RecentlyPlayedItem[] RecentlyPlayed { get; set; } = [];
        public AlbumSummaryItem[] RecentlyAdded { get; set; } = [];
        public SongItem[] OnRepeat { get; set; } = [];
    }

    public class HomeStatsItem
    {
        public required int SongCount { get; set; }
        public required int AlbumCount { get; set; }
        public required int ArtistCount { get; set; }
        public required int NewThisWeekCount { get; set; }
    }

    /// <summary>Something the user started playing: an album, playlist, artist, radio or a song on its own, newest first</summary>
    public class RecentlyPlayedItem
    {
        public required RecentlyPlayedKind Kind { get; set; }

        /// <summary>The album, playlist, artist or song id; for a radio, its seed ("song:{id}", "album:{id}", "artist:{id}")</summary>
        public required string Id { get; set; }

        public required string Name { get; set; }

        /// <summary>The artist for an album or a song; what it is otherwise ("Playlist", "Radio", "Artist")</summary>
        public required string Subtitle { get; set; }

        /// <summary>The year for an album, the song count for a playlist</summary>
        public string? Meta { get; set; }

        public string? CoverArtId { get; set; }
        public required DateTime PlayedAt { get; set; }

        /// <summary>Set for a song played on its own, so Home can play it again</summary>
        public SongItem? Song { get; set; }
    }
}
