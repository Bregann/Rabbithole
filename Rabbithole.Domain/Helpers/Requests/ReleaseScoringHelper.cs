using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Requests;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Helpers.Requests
{
    /// <summary>
    /// Scores each release on what makes a good download: the right number of tracks, a size that fits its format and the
    /// album's length, no rejections from Lidarr and a better format. Soulseek gets a small nudge, so it wins when the
    /// rest is roughly equal, and torrents with no one seeding lose out.
    /// </summary>
    public partial class ReleaseScoringHelper : IReleaseScoringHelper
    {
        // Track count
        private const int ExactTracks = 30;
        private const int OneTrackOut = -5;
        private const int WrongTracks = -30;

        // Size
        private const int ExpectedSize = 20;
        private const int SmallSize = -40;
        private const int LargeSize = -15;

        // Lidarr's own verdict and the download source
        private const int RejectedPenalty = -100;
        private const int DiscographyPenalty = -20;
        private const int SoulseekBonus = 8;
        private const int UnavailablePenalty = -200;
        private const int NoSeedersPenalty = -40;
        private const int FewSeedersPenalty = -10;
        private const int WellSeededBonus = 5;

        /// <summary>Used to work out a bitrate from the track count when the album's length isn't known</summary>
        private const int AssumedTrackSeconds = 240;

        public ScoredRelease[] Rank(LidarrRelease[] releases, ReleaseExpectation expectation, bool soulseekAvailable)
        {
            var scored = releases
                .Select(release => Score(release, expectation, soulseekAvailable))
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Protocol == ReleaseProtocol.Soulseek ? 0 : 1)
                .ThenByDescending(x => x.Release.Seeders ?? 0)
                .ToList();

            var recommended = scored.FirstOrDefault(x => !x.Release.Rejected && !x.IsUnavailable && x.Score > 0);

            return [.. scored.Select(x => x == recommended ? Recommend(x) : x)];
        }

        /// <summary>Soulseek by Lidarr's protocol name (Tubifarry's SoulseekDownloadProtocol) or the indexer's name</summary>
        public static ReleaseProtocol GetProtocol(LidarrRelease release)
        {
            var protocol = release.Protocol ?? "";
            var indexer = release.Indexer ?? "";

            if (ContainsAny(protocol, "soulseek", "slsk") || ContainsAny(indexer, "soulseek", "slsk"))
            {
                return ReleaseProtocol.Soulseek;
            }

            if (ContainsAny(protocol, "torrent"))
            {
                return ReleaseProtocol.Torrent;
            }

            return ContainsAny(protocol, "usenet") ? ReleaseProtocol.Usenet : ReleaseProtocol.Other;
        }

        /// <summary>"12 tracks", "[12 trk]" or "12 files" in the title; Lidarr itself doesn't report a release's track count</summary>
        public static int? GetTrackCount(string title)
        {
            var match = TrackCountPattern().Match(title);
            return match.Success && int.TryParse(match.Groups[1].Value, out var count) && count > 0 ? count : null;
        }

        private static ScoredRelease Score(LidarrRelease release, ReleaseExpectation expectation, bool soulseekAvailable)
        {
            var protocol = GetProtocol(release);
            var trackCount = GetTrackCount(release.Title);
            var kbps = GetKbps(release.Size, expectation, trackCount);
            var sizeVerdict = GetSizeVerdict(release.Quality?.Quality?.Name, kbps);
            var unavailable = protocol == ReleaseProtocol.Soulseek && !soulseekAvailable;

            var score = TrackScore(trackCount, expectation.TrackCount)
                + SizeScore(sizeVerdict)
                + QualityScore(release.Quality?.Quality?.Name)
                + SeederScore(protocol, release.Seeders)
                + (release.Rejected ? RejectedPenalty : 0)
                + (release.Discography ? DiscographyPenalty : 0)
                + (protocol == ReleaseProtocol.Soulseek ? (unavailable ? UnavailablePenalty : SoulseekBonus) : 0);

            return new ScoredRelease
            {
                Release = release,
                Protocol = protocol,
                TrackCount = trackCount,
                Kbps = kbps,
                SizeVerdict = sizeVerdict,
                IsUnavailable = unavailable,
                Score = score
            };
        }

        private static ScoredRelease Recommend(ScoredRelease release) => new()
        {
            Release = release.Release,
            Protocol = release.Protocol,
            TrackCount = release.TrackCount,
            Kbps = release.Kbps,
            SizeVerdict = release.SizeVerdict,
            IsUnavailable = release.IsUnavailable,
            Score = release.Score,
            IsRecommended = true
        };

        private static int TrackScore(int? releaseTracks, int? expectedTracks)
        {
            if (releaseTracks == null || expectedTracks is null or <= 0)
            {
                return 0;
            }

            var difference = Math.Abs(releaseTracks.Value - expectedTracks.Value);
            return difference switch
            {
                0 => ExactTracks,
                1 => OneTrackOut,
                _ => WrongTracks
            };
        }

        private static int SizeScore(ReleaseSizeVerdict verdict) => verdict switch
        {
            ReleaseSizeVerdict.Expected => ExpectedSize,
            ReleaseSizeVerdict.SuspiciouslySmall => SmallSize,
            ReleaseSizeVerdict.SuspiciouslyLarge => LargeSize,
            _ => 0
        };

        /// <summary>From the album's length, or failing that its track count at about four minutes a track</summary>
        private static int? GetKbps(long sizeBytes, ReleaseExpectation expectation, int? releaseTracks)
        {
            var seconds = expectation.DurationSeconds is > 0
                ? expectation.DurationSeconds.Value
                : (releaseTracks ?? expectation.TrackCount) * AssumedTrackSeconds;

            if (seconds is null or <= 0 || sizeBytes <= 0)
            {
                return null;
            }

            return (int)Math.Round(sizeBytes * 8.0 / 1000 / seconds.Value);
        }

        private static ReleaseSizeVerdict GetSizeVerdict(string? quality, int? kbps)
        {
            var range = ExpectedKbps(quality);

            if (kbps == null || range == null)
            {
                return ReleaseSizeVerdict.Unknown;
            }

            if (kbps < range.Value.Min)
            {
                return ReleaseSizeVerdict.SuspiciouslySmall;
            }

            return kbps > range.Value.Max ? ReleaseSizeVerdict.SuspiciouslyLarge : ReleaseSizeVerdict.Expected;
        }

        /// <summary>The bitrates a whole album in this format usually works out at, with room for cover art and logs</summary>
        private static (int Min, int Max)? ExpectedKbps(string? quality)
        {
            var name = (quality ?? "").ToLowerInvariant();

            if (IsLossless(name))
            {
                return IsHiRes(name) ? (1200, 7000) : (400, 1700);
            }

            if (name.Contains("320"))
            {
                return (270, 380);
            }

            if (name.Contains("v0"))
            {
                return (180, 320);
            }

            if (name.Contains("v2"))
            {
                return (140, 260);
            }

            if (name.Contains("256"))
            {
                return (210, 300);
            }

            if (name.Contains("192"))
            {
                return (150, 230);
            }

            return name.Contains("128") ? (100, 160) : null;
        }

        private static int QualityScore(string? quality)
        {
            var name = (quality ?? "").ToLowerInvariant();

            if (IsLossless(name))
            {
                return IsHiRes(name) ? 30 : 28;
            }

            if (name.Contains("320"))
            {
                return 18;
            }

            if (name.Contains("v0"))
            {
                return 15;
            }

            if (name.Contains("256") || name.Contains("v2"))
            {
                return 10;
            }

            return name is "" or "unknown" ? 0 : 4;
        }

        private static int SeederScore(ReleaseProtocol protocol, int? seeders)
        {
            if (protocol != ReleaseProtocol.Torrent || seeders == null)
            {
                return 0;
            }

            return seeders.Value switch
            {
                0 => NoSeedersPenalty,
                < 3 => FewSeedersPenalty,
                >= 10 => WellSeededBonus,
                _ => 0
            };
        }

        private static bool IsLossless(string name) => ContainsAny(name, "flac", "alac", "wav", "ape", "wavpack", "lossless");

        private static bool IsHiRes(string name) => ContainsAny(name, "24bit", "24-bit", "24 bit", "hi-res", "hires");

        private static bool ContainsAny(string value, params string[] parts) => parts.Any(part => value.Contains(part, StringComparison.OrdinalIgnoreCase));

        [GeneratedRegex(@"\b(\d{1,3})\s*(?:tracks?|trks?|files?)\b", RegexOptions.IgnoreCase)]
        private static partial Regex TrackCountPattern();
    }
}
