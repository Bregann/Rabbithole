namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    /// <summary>What a pasted YouTube link is, shown before it's downloaded</summary>
    public class GetYouTubeInfoDto
    {
        public required string Title { get; set; }

        /// <summary>The artist for YouTube Music, else the channel</summary>
        public string? Channel { get; set; }

        public string? ThumbnailUrl { get; set; }
        public required bool IsPlaylist { get; set; }

        /// <summary>A video's length; null for a playlist</summary>
        public int? DurationSeconds { get; set; }

        /// <summary>How many videos will be saved: 1 for a video, up to the limit for a playlist</summary>
        public required int ItemCount { get; set; }

        /// <summary>How many videos the whole playlist has, when that's more than will be saved</summary>
        public int? TotalCount { get; set; }
    }
}
