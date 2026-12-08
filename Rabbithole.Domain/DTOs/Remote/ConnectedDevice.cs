using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Remote
{
    /// <summary>One open connection in the device registry. Lives only in memory: devices register again when they reconnect</summary>
    public class ConnectedDevice
    {
        public required int UserId { get; set; }
        public required string ConnectionId { get; set; }
        public required string DeviceId { get; set; }
        public required string Name { get; set; }
        public required RemoteDeviceKind Kind { get; set; }
        public SongItem? CurrentSong { get; set; }
        public bool IsPlaying { get; set; }
        public double PositionSeconds { get; set; }
        public double Volume { get; set; } = 1;
        public required DateTime ConnectedAt { get; set; }
    }
}
