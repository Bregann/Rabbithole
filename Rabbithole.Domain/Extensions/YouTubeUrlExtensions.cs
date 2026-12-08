namespace Rabbithole.Domain.Extensions
{
    public static class YouTubeUrlExtensions
    {
        private static readonly string[] _hosts = ["youtube.com", "www.youtube.com", "m.youtube.com", "music.youtube.com", "youtu.be"];

        /// <summary>
        /// Only YouTube links go to yt-dlp: it can fetch from thousands of sites, and the API must not be a way to make the
        /// server fetch anything else (such as addresses on the home network)
        /// </summary>
        public static bool IsYouTubeUrl(this string? url)
        {
            return Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                && uri.IsDefaultPort
                && string.IsNullOrEmpty(uri.UserInfo)
                && _hosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase);
        }
    }
}
