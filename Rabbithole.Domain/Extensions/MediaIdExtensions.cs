using System.Globalization;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>
    /// Podcast episodes play through the same stream and cover art endpoints as songs, so they get ids those endpoints can
    /// tell apart from Navidrome's: "episode-12" for an episode and "podcast-3" for a podcast's artwork. Navidrome's own
    /// ids never look like these
    /// </summary>
    public static class MediaIdExtensions
    {
        private const string EpisodePrefix = "episode-";
        private const string PodcastPrefix = "podcast-";

        public static string ToEpisodeMediaId(this int episodeId) => $"{EpisodePrefix}{episodeId.ToString(CultureInfo.InvariantCulture)}";

        public static string ToPodcastCoverArtId(this int podcastId) => $"{PodcastPrefix}{podcastId.ToString(CultureInfo.InvariantCulture)}";

        public static bool TryGetEpisodeId(this string mediaId, out int episodeId) => TryParse(mediaId, EpisodePrefix, out episodeId);

        public static bool TryGetPodcastCoverId(this string coverArtId, out int podcastId) => TryParse(coverArtId, PodcastPrefix, out podcastId);

        public static bool IsEpisodeMediaId(this string mediaId) => mediaId.TryGetEpisodeId(out _);

        private static bool TryParse(string id, string prefix, out int value)
        {
            value = 0;
            return id.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(id.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out value)
                && value > 0;
        }
    }
}
