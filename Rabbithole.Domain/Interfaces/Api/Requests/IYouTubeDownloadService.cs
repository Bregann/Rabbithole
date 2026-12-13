namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    /// <summary>The background side of YouTube downloads, run by Hangfire</summary>
    public interface IYouTubeDownloadService
    {
        /// <summary>Downloads one queued link, keeping its progress and outcome up to date. Does nothing once it's finished</summary>
        Task RunDownload(int downloadId);

        /// <summary>Keeps yt-dlp up to date (a daily job)</summary>
        Task UpdateYtDlp();
    }
}
