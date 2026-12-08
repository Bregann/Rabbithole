using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    public class GetYouTubeDownloadsDto
    {
        /// <summary>False until the YouTubeDownloadPath setting is set; the app hides YouTube then</summary>
        public required bool Enabled { get; set; }

        /// <summary>The signed-in user's downloads, newest first</summary>
        public YouTubeDownloadItem[] Downloads { get; set; } = [];
    }

    public class YouTubeDownloadItem
    {
        public required int Id { get; set; }
        public required string Url { get; set; }
        public required string Title { get; set; }
        public string? Channel { get; set; }
        public string? ThumbnailUrl { get; set; }
        public required int ItemCount { get; set; }
        public required YouTubeDownloadStatus Status { get; set; }

        /// <summary>0 to 1 while downloading</summary>
        public double? Progress { get; set; }

        /// <summary>Why it failed, or which of a playlist's videos couldn't be saved</summary>
        public string? Message { get; set; }

        public required DateTime RequestedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
    }
}
