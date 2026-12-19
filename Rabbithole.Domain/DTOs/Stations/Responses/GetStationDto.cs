using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Stations.Responses
{
    public class GetStationDto
    {
        public required string Name { get; set; }

        /// <summary>The host's name, or null when stations play without a host (no voice set up)</summary>
        public string? HostName { get; set; }

        /// <summary>Songs with the host's clips (kind HostClip) between them</summary>
        public SongItem[] Items { get; set; } = [];
    }
}
