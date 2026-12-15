using Rabbithole.Domain.DTOs.Navidrome;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>
    /// Spots live recordings by how they're titled, for radio's "Leave out live songs". A bare "live" isn't enough
    /// ("Live Forever", "Live and Let Die", the album "Live Through This"), so it has to read as a label:
    /// "Song (Live)", "Song [Live at Leeds]", "Song - Live", or "Live at / from / in / on ...", or an album called just "Live"
    /// </summary>
    public static partial class LiveRecordingExtensions
    {
        public static bool IsLiveRecording(this NavidromeSong song)
        {
            return song.Title.IsLiveTitle() || (song.Album != null && (song.Album.IsLiveTitle() || song.Album.Trim().Equals("Live", StringComparison.OrdinalIgnoreCase)));
        }

        public static bool IsLiveTitle(this string title)
        {
            return BracketedLive().IsMatch(title) || DashedLive().IsMatch(title) || LiveAtAPlace().IsMatch(title);
        }

        /// <summary>"(Live)", "[Live at Wembley]", "(Recorded Live, 1972)"</summary>
        [GeneratedRegex(@"[\(\[][^\)\]]*\blive\b[^\)\]]*[\)\]]", RegexOptions.IgnoreCase)]
        private static partial Regex BracketedLive();

        /// <summary>"Song - Live", "Song - Live at the BBC"</summary>
        [GeneratedRegex(@"\s[-–—]\s+live\b", RegexOptions.IgnoreCase)]
        private static partial Regex DashedLive();

        /// <summary>"Live at Leeds", "Live from Austin, TX", "Live in Berlin", "Live on Letterman"</summary>
        [GeneratedRegex(@"\blive\s+(?:at|from|in|on)\b", RegexOptions.IgnoreCase)]
        private static partial Regex LiveAtAPlace();
    }
}
