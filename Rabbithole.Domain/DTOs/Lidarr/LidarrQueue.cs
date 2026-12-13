namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>A page of Lidarr's download queue (GET /api/v1/queue)</summary>
    public class LidarrQueuePage
    {
        public int TotalRecords { get; set; }
        public LidarrQueueRecord[] Records { get; set; } = [];
    }

    public class LidarrQueueRecord
    {
        public int Id { get; set; }
        public int? ArtistId { get; set; }
        public int? AlbumId { get; set; }
        public string? Title { get; set; }
        public decimal Size { get; set; }
        public decimal Sizeleft { get; set; }

        /// <summary>The download client's own status, e.g. downloading, queued, paused, completed, failed, warning</summary>
        public string? Status { get; set; }

        /// <summary>ok, warning or error</summary>
        public string? TrackedDownloadStatus { get; set; }

        /// <summary>downloading, downloadFailed, downloadFailedPending, importBlocked, importPending, importing, importFailed, imported or ignored</summary>
        public string? TrackedDownloadState { get; set; }

        public LidarrQueueStatusMessage[] StatusMessages { get; set; } = [];
        public string? ErrorMessage { get; set; }
        public string? Protocol { get; set; }
        public string? DownloadClient { get; set; }
        public string? Indexer { get; set; }
    }

    public class LidarrQueueStatusMessage
    {
        public string? Title { get; set; }
        public string[] Messages { get; set; } = [];
    }
}
