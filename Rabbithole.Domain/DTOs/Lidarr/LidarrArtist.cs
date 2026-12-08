using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>
    /// Lidarr's ArtistResource (/api/v1/artist and /api/v1/artist/lookup). Adding an artist posts the lookup's copy back
    /// with the profiles, root folder and add options filled in, so the fields Lidarr sends are kept.
    /// </summary>
    public class LidarrArtist
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int Id { get; set; }

        public string ArtistName { get; set; } = "";
        public string ForeignArtistId { get; set; } = "";
        public string? Overview { get; set; }
        public string? Disambiguation { get; set; }
        public string? ArtistType { get; set; }
        public string? Status { get; set; }
        public string? RemotePoster { get; set; }
        public LidarrImage[] Images { get; set; } = [];
        public LidarrLink[] Links { get; set; } = [];
        public string[] Genres { get; set; } = [];
        public string? Path { get; set; }
        public string? RootFolderPath { get; set; }
        public int QualityProfileId { get; set; }
        public int MetadataProfileId { get; set; }
        public bool Monitored { get; set; }

        /// <summary>all, none or new</summary>
        public string? MonitorNewItems { get; set; }

        public int[] Tags { get; set; } = [];

        /// <summary>When Lidarr added the artist; its albums arrive a little after, once Lidarr has refreshed them</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DateTime? Added { get; set; }

        public LidarrArtistAddOptions? AddOptions { get; set; }
        public LidarrArtistStatistics? Statistics { get; set; }
    }

    public class LidarrArtistAddOptions
    {
        /// <summary>Which albums to monitor: all, future, missing, existing, latest, first or none</summary>
        public string Monitor { get; set; } = "none";

        public bool Monitored { get; set; }
        public bool SearchForMissingAlbums { get; set; }
        public string[] AlbumsToMonitor { get; set; } = [];
    }

    public class LidarrArtistStatistics
    {
        public int AlbumCount { get; set; }
        public int TrackFileCount { get; set; }
        public int TrackCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    public class LidarrImage
    {
        /// <summary>poster, cover, fanart, banner, logo, ...</summary>
        public string? CoverType { get; set; }

        public string? Url { get; set; }
        public string? RemoteUrl { get; set; }
    }

    public class LidarrLink
    {
        public string? Url { get; set; }
        public string? Name { get; set; }
    }
}
