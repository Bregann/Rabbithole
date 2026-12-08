using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.YouTube
{
    /// <summary>What <c>yt-dlp -J --flat-playlist</c> prints for a video or a playlist (only the fields Rabbithole reads)</summary>
    public class YtDlpInfo
    {
        /// <summary>"playlist" for a playlist; "video" or missing for a video</summary>
        [JsonPropertyName("_type")]
        public string? Type { get; set; }

        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        /// <summary>YouTube Music's track name, when there is one</summary>
        [JsonPropertyName("track")]
        public string? Track { get; set; }

        [JsonPropertyName("artist")]
        public string? Artist { get; set; }

        [JsonPropertyName("channel")]
        public string? Channel { get; set; }

        [JsonPropertyName("uploader")]
        public string? Uploader { get; set; }

        /// <summary>Seconds</summary>
        [JsonPropertyName("duration")]
        public double? Duration { get; set; }

        [JsonPropertyName("thumbnail")]
        public string? Thumbnail { get; set; }

        [JsonPropertyName("thumbnails")]
        public YtDlpThumbnail[] Thumbnails { get; set; } = [];

        /// <summary>How many videos the whole playlist has, which can be more than <see cref="Entries"/></summary>
        [JsonPropertyName("playlist_count")]
        public int? PlaylistCount { get; set; }

        [JsonPropertyName("entries")]
        public YtDlpInfo[] Entries { get; set; } = [];
    }

    public class YtDlpThumbnail
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }
}
