using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Remote.Responses
{
    /// <summary>The signed-in user's connected devices, sent to each of them whenever one changes</summary>
    public class GetRemoteDevicesDto
    {
        public RemoteDeviceItem[] Devices { get; set; } = [];
    }

    public class RemoteDeviceItem
    {
        public required string DeviceId { get; set; }
        public required string Name { get; set; }
        public required RemoteDeviceKind Kind { get; set; }
        public SongItem? CurrentSong { get; set; }
        public required bool IsPlaying { get; set; }
        public required double PositionSeconds { get; set; }
        public required double Volume { get; set; }
    }
}
