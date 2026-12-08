namespace Rabbithole.Domain.DTOs.YouTube
{
    /// <summary>How a yt-dlp download went: a playlist can save some of its videos and fail on others</summary>
    public class YtDlpDownloadResult
    {
        public required int SavedCount { get; init; }

        /// <summary>yt-dlp's first error, when it reported one</summary>
        public string? Error { get; init; }
    }
}
