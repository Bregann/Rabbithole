namespace Rabbithole.Domain.DTOs.Requests.Requests
{
    public class GrabReleaseRequest
    {
        public required int RequestId { get; set; }

        /// <summary>The release's guid and indexer id from GetReleases, which Lidarr finds it by</summary>
        public required string Guid { get; set; }

        public required int IndexerId { get; set; }
    }
}
