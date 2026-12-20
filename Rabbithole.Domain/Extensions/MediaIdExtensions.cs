using System.Globalization;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>
    /// Podcast episodes and audiobooks play through the same stream and cover art endpoints as songs, so they get ids those
    /// endpoints can tell apart from Navidrome's: "episode-12" for an episode, "podcast-3" for a podcast's artwork,
    /// "bookpart-40" for one file of an audiobook, "audiobook-5" for a book's cover and "hostclip-7" for something a station's
    /// host says. Navidrome's own ids never look like these
    /// </summary>
    public static class MediaIdExtensions
    {
        private const string EpisodePrefix = "episode-";
        private const string PodcastPrefix = "podcast-";
        private const string AudiobookPartPrefix = "bookpart-";
        private const string AudiobookPrefix = "audiobook-";
        private const string HostClipPrefix = "hostclip-";

        public static string ToEpisodeMediaId(this int episodeId) => $"{EpisodePrefix}{episodeId.ToString(CultureInfo.InvariantCulture)}";

        public static string ToPodcastCoverArtId(this int podcastId) => $"{PodcastPrefix}{podcastId.ToString(CultureInfo.InvariantCulture)}";

        public static bool TryGetEpisodeId(this string mediaId, out int episodeId) => TryParse(mediaId, EpisodePrefix, out episodeId);

        public static bool TryGetPodcastCoverId(this string coverArtId, out int podcastId) => TryParse(coverArtId, PodcastPrefix, out podcastId);

        public static string ToAudiobookPartMediaId(this int audiobookFileId) => $"{AudiobookPartPrefix}{audiobookFileId.ToString(CultureInfo.InvariantCulture)}";

        public static string ToAudiobookCoverArtId(this int audiobookId) => $"{AudiobookPrefix}{audiobookId.ToString(CultureInfo.InvariantCulture)}";

        public static bool TryGetAudiobookPartId(this string mediaId, out int audiobookFileId) => TryParse(mediaId, AudiobookPartPrefix, out audiobookFileId);

        public static bool TryGetAudiobookCoverId(this string coverArtId, out int audiobookId) => TryParse(coverArtId, AudiobookPrefix, out audiobookId);

        public static string ToHostClipMediaId(this int stationClipId) => $"{HostClipPrefix}{stationClipId.ToString(CultureInfo.InvariantCulture)}";

        public static bool TryGetHostClipId(this string mediaId, out int stationClipId) => TryParse(mediaId, HostClipPrefix, out stationClipId);

        /// <summary>Episodes and audiobook parts: they keep their place</summary>
        public static bool IsSpokenWordMediaId(this string mediaId) => mediaId.TryGetEpisodeId(out _) || mediaId.TryGetAudiobookPartId(out _);

        /// <summary>Episodes, audiobook parts and host clips: Rabbithole's own media, which Navidrome doesn't know (no scrobbling, not in its play queue)</summary>
        public static bool IsOwnMediaId(this string mediaId) => mediaId.IsSpokenWordMediaId() || mediaId.TryGetHostClipId(out _);

        private static bool TryParse(string id, string prefix, out int value)
        {
            value = 0;
            return id.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(id.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out value)
                && value > 0;
        }
    }
}
