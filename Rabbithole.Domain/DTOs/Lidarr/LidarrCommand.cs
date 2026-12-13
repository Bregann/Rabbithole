namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>The body of POST /api/v1/command for an album search</summary>
    public class LidarrCommand
    {
        public string Name { get; set; } = "";
        public int[] AlbumIds { get; set; } = [];
    }
}
