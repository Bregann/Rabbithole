namespace Rabbithole.Domain.DTOs.Lidarr
{
    /// <summary>A Lidarr root folder (GET /api/v1/rootfolder), with the profiles it gives new artists</summary>
    public class LidarrRootFolder
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string Path { get; set; } = "";
        public int DefaultMetadataProfileId { get; set; }
        public int DefaultQualityProfileId { get; set; }
    }
}
