using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Requests
{
    /// <summary>A release from Lidarr's interactive search with Rabbithole's judgement of it</summary>
    public class ScoredRelease
    {
        public required LidarrRelease Release { get; init; }
        public required ReleaseProtocol Protocol { get; init; }

        /// <summary>From the release's title, when it says; Lidarr doesn't report it</summary>
        public int? TrackCount { get; init; }

        /// <summary>The bitrate the size works out at, when the album's length or track count is known</summary>
        public int? Kbps { get; init; }

        public required ReleaseSizeVerdict SizeVerdict { get; init; }

        /// <summary>A Soulseek release while slskd is disconnected: it can't download</summary>
        public required bool IsUnavailable { get; init; }

        public required int Score { get; init; }
        public bool IsRecommended { get; init; }
    }
}
