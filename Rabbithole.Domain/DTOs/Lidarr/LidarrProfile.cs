namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>A quality or metadata profile (GET /api/v1/qualityprofile, /api/v1/metadataprofile)</summary>
    public class LidarrProfile
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }
}
