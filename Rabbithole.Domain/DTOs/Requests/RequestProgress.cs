using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Requests
{
    /// <summary>Where one request has got to in Lidarr</summary>
    public class RequestProgress
    {
        public required RequestStatus Status { get; init; }

        /// <summary>0 to 1 while downloading, when the download client reports sizes</summary>
        public double? Progress { get; init; }

        /// <summary>Why it failed, or what it's waiting on, in Lidarr's words</summary>
        public string? Message { get; init; }
    }
}
