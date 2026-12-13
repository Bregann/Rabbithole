using Rabbithole.Domain.DTOs.YouTube;

namespace Rabbithole.Domain.Interfaces.Helpers.YouTube
{
    /// <summary>yt-dlp, run inside the API container, for saving YouTube videos and playlists as audio</summary>
    public interface IYtDlpClient
    {
        /// <summary>The YouTubeDownloadPath setting is set</summary>
        bool IsConfigured { get; }

        /// <summary>The video's or playlist's details; null when YouTube says it doesn't exist or can't be watched</summary>
        Task<YtDlpInfo?> GetInfo(string url);

        /// <summary>
        /// Throws when the download folder isn't mounted or the API can't write to it, so a download fails straight away
        /// rather than after yt-dlp has read the link
        /// </summary>
        void CheckDownloadFolder();

        /// <summary>Saves a video, or the first <paramref name="maxItems"/> of a playlist, as audio into the download folder</summary>
        Task<YtDlpDownloadResult> Download(string url, int maxItems, Action<double> onProgress);

        /// <summary>Updates yt-dlp itself: YouTube changes often, and old versions stop working</summary>
        Task Update();
    }
}
