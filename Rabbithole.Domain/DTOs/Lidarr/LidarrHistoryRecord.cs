namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>One event from Lidarr's history (GET /api/v1/history/artist?artistId=&amp;albumId=)</summary>
    public class LidarrHistoryRecord
    {
        public int Id { get; set; }
        public int AlbumId { get; set; }
        public int ArtistId { get; set; }
        public string? SourceTitle { get; set; }
        public DateTime Date { get; set; }

        /// <summary>grabbed, downloadFailed, albumImportIncomplete, downloadImported, trackFileImported, downloadIgnored, ...</summary>
        public string? EventType { get; set; }

        public Dictionary<string, string?> Data { get; set; } = [];
    }
}
