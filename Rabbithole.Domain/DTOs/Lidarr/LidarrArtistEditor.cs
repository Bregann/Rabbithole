using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>
    /// The body of PUT /api/v1/artist/editor. Lidarr changes only the fields that are sent, where PUT /api/v1/artist/{id}
    /// would need the whole artist back.
    /// </summary>
    public class LidarrArtistEditor
    {
        public int[] ArtistIds { get; set; } = [];

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? Monitored { get; set; }

        /// <summary>all, none or new</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? MonitorNewItems { get; set; }
    }
}
