using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>
    /// Lidarr's AlbumResource (/api/v1/album and /api/v1/album/lookup). A lookup result carries its artist, and adding the
    /// album posts it back with that artist's profiles and root folder filled in.
    /// </summary>
    public class LidarrAlbum
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string? Disambiguation { get; set; }
        public string? Overview { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int ArtistId { get; set; }

        public string ForeignAlbumId { get; set; } = "";
        public bool Monitored { get; set; }
        public bool AnyReleaseOk { get; set; } = true;

        /// <summary>The monitored release's length in milliseconds; 0 when Lidarr doesn't know</summary>
        public int Duration { get; set; }

        /// <summary>Album, EP, Single, Broadcast or Other</summary>
        public string? AlbumType { get; set; }

        public string[] SecondaryTypes { get; set; } = [];
        public DateTime? ReleaseDate { get; set; }

        /// <summary>
        /// The album's releases (editions), each with its track count. Kept as raw JSON so adding the album sends back
        /// exactly what the lookup gave
        /// </summary>
        public JsonElement[]? Releases { get; set; }

        public string[] Genres { get; set; } = [];
        public LidarrImage[] Images { get; set; } = [];
        public LidarrLink[] Links { get; set; } = [];
        public string? RemoteCover { get; set; }
        public LidarrArtist? Artist { get; set; }
        public LidarrAlbumStatistics? Statistics { get; set; }
        public LidarrAlbumAddOptions? AddOptions { get; set; }
    }

    public class LidarrAlbumStatistics
    {
        public int TrackFileCount { get; set; }
        public int TrackCount { get; set; }
        public int TotalTrackCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    public class LidarrAlbumAddOptions
    {
        /// <summary>Start a search as soon as the album is added</summary>
        public bool SearchForNewAlbum { get; set; }
    }

    /// <summary>The body of PUT /api/v1/album/monitor</summary>
    public class LidarrAlbumsMonitored
    {
        public int[] AlbumIds { get; set; } = [];
        public bool Monitored { get; set; }
    }
}
