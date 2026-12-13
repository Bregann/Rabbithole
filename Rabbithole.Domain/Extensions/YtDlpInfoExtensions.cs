using Rabbithole.Domain.DTOs.YouTube;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>What the Requests page shows for a link, from yt-dlp's details</summary>
    public static class YtDlpInfoExtensions
    {
        public static bool IsPlaylist(this YtDlpInfo info) => string.Equals(info.Type, "playlist", StringComparison.OrdinalIgnoreCase);

        /// <summary>A playlist yt-dlp found nothing in, which is as good as a link with nothing there</summary>
        public static bool IsEmptyPlaylist(this YtDlpInfo info) => info.IsPlaylist() && info.Entries.Length == 0 && (info.PlaylistCount ?? 0) == 0;

        /// <summary>How many files the download will save: 1 for a video, a playlist's videos up to <paramref name="max"/></summary>
        public static int ItemCount(this YtDlpInfo info, int max) =>
            info.IsPlaylist() ? Math.Min(info.PlaylistCount ?? info.Entries.Length, max) : 1;

        public static string DisplayTitle(this YtDlpInfo info) => info.Track ?? info.Title ?? info.Id;

        /// <summary>The artist for YouTube Music, else the channel; " - Topic" is YouTube's name for an artist's automatic channel</summary>
        public static string? DisplayChannel(this YtDlpInfo info) =>
            (info.Artist ?? info.Channel ?? info.Uploader)?.Replace(" - Topic", "", StringComparison.Ordinal);

        public static string? ThumbnailUrl(this YtDlpInfo info) =>
            info.Thumbnail
            ?? info.Thumbnails.LastOrDefault(x => x.Url != null)?.Url
            ?? info.Entries.FirstOrDefault()?.Thumbnails.LastOrDefault(x => x.Url != null)?.Url;
    }
}
