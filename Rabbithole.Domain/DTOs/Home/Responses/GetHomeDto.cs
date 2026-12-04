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

    /// <summary>An album or a playlist, newest first</summary>
    public class RecentlyPlayedItem
    {
        public required RecentlyPlayedKind Kind { get; set; }
        public required string Id { get; set; }
        public required string Name { get; set; }

        /// <summary>The artist for an album, "Playlist" for a playlist</summary>
        public required string Subtitle { get; set; }

        /// <summary>The year for an album, the song count for a playlist</summary>
        public string? Meta { get; set; }

        public string? CoverArtId { get; set; }
        public required DateTime PlayedAt { get; set; }
    }
}
