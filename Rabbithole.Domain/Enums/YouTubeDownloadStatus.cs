namespace Rabbithole.Domain.Enums
{
    public enum YouTubeDownloadStatus
    {
        /// <summary>Waiting for a background job to pick it up</summary>
        Queued,
        Downloading,
        Done,
        Failed
    }
}
