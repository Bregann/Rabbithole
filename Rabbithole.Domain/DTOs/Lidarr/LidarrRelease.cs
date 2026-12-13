namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>
    /// One result of Lidarr's interactive search (GET /api/v1/release?albumId=), its ReleaseResource. Lidarr caches each
    /// one for 30 minutes under its indexer id and guid, which is all a grab sends back.
    /// </summary>
    public class LidarrRelease
    {
        public string Guid { get; set; } = "";
        public LidarrQualityModel? Quality { get; set; }
        public int QualityWeight { get; set; }
        public int Age { get; set; }
        public double AgeHours { get; set; }
        public long Size { get; set; }
        public int IndexerId { get; set; }
        public string? Indexer { get; set; }
        public string? ReleaseGroup { get; set; }
        public string Title { get; set; } = "";
        public bool Discography { get; set; }
        public string? ArtistName { get; set; }
        public string? AlbumTitle { get; set; }
        public bool Approved { get; set; }
        public bool TemporarilyRejected { get; set; }
        public bool Rejected { get; set; }
        public string[] Rejections { get; set; } = [];
        public DateTime? PublishDate { get; set; }
        public string? InfoUrl { get; set; }
        public bool DownloadAllowed { get; set; }
        public int ReleaseWeight { get; set; }
        public int CustomFormatScore { get; set; }
        public int? Seeders { get; set; }
        public int? Leechers { get; set; }

        /// <summary>
        /// The download protocol's type name: TorrentDownloadProtocol, UsenetDownloadProtocol, or a plugin's own
        /// (Tubifarry's Soulseek indexer sends SoulseekDownloadProtocol). Older Lidarr sent torrent or usenet
        /// </summary>
        public string? Protocol { get; set; }
    }

    public class LidarrQualityModel
    {
        public LidarrQuality? Quality { get; set; }
    }

    public class LidarrQuality
    {
        public int Id { get; set; }

        /// <summary>FLAC, FLAC 24bit, ALAC, MP3-320, MP3-VBR-V0, AAC-256, Unknown, ...</summary>
        public string Name { get; set; } = "";
    }

    /// <summary>The body of POST /api/v1/release: Lidarr finds the cached result by these two</summary>
    public class LidarrGrabRequest
    {
        public string Guid { get; set; } = "";
        public int IndexerId { get; set; }
    }
}
