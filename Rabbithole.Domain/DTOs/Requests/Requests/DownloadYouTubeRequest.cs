namespace Rabbithole.Domain.DTOs.Requests.Requests
{
    public class DownloadYouTubeRequest
    {
        /// <summary>A YouTube or YouTube Music link to a video or a playlist</summary>
        public required string Url { get; set; }
    }
}
