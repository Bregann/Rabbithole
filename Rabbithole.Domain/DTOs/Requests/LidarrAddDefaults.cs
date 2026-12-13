namespace Rabbithole.Domain.DTOs.Requests
{
    /// <summary>The profiles and root folder Rabbithole gives artists it adds to Lidarr</summary>
    public class LidarrAddDefaults
    {
        public required int QualityProfileId { get; init; }
        public required int MetadataProfileId { get; init; }
        public required string RootFolderPath { get; init; }
    }
}
