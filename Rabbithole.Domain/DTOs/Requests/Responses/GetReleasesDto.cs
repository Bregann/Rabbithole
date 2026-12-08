using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    /// <summary>Lidarr's interactive search for a requested album, best first</summary>
    public class GetReleasesDto
    {
        public required int RequestId { get; set; }
        public required string ArtistName { get; set; }
        public required string AlbumTitle { get; set; }
        public string? CoverUrl { get; set; }

        /// <summary>Tracks on the edition Lidarr monitors, which each release is compared with</summary>
        public int? ExpectedTrackCount { get; set; }

        public int? DurationSeconds { get; set; }

        /// <summary>Whether Soulseek releases can download right now</summary>
        public required SoulseekState Soulseek { get; set; }

        public ReleaseItem[] Releases { get; set; } = [];
    }

    public class ReleaseItem
    {
        public required string Guid { get; set; }
        public required int IndexerId { get; set; }
        public required string Indexer { get; set; }
        public required ReleaseProtocol Protocol { get; set; }
        public required string Title { get; set; }
        public required long SizeBytes { get; set; }

        /// <summary>From the release's title, when it says</summary>
        public int? TrackCount { get; set; }

        /// <summary>The bitrate its size works out at for this album</summary>
        public int? Kbps { get; set; }

        /// <summary>Lidarr's name for the format, e.g. FLAC or MP3-320</summary>
        public required string Quality { get; set; }

        public int? Seeders { get; set; }
        public int? Leechers { get; set; }

        /// <summary>Why Lidarr wouldn't pick it itself; it can still be grabbed</summary>
        public string[] Rejections { get; set; } = [];

        public required double AgeHours { get; set; }
        public required ReleaseSizeVerdict SizeVerdict { get; set; }

        /// <summary>A Soulseek release while Soulseek is disconnected</summary>
        public required bool IsUnavailable { get; set; }

        public required bool IsRecommended { get; set; }
    }
}
