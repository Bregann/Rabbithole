using Rabbithole.Domain.DTOs.Remote;
using Rabbithole.Domain.Interfaces.Helpers.Remote;

namespace Rabbithole.Domain.Helpers.Remote
{
    /// <summary>
    /// In-memory registry of connected devices. Registered as a singleton; every read and write takes the lock, and
    /// reads hand out copies so callers never see a device change underneath them
    /// </summary>
    public class RemoteDeviceRegistry : IRemoteDeviceRegistry
    {
        /// <summary>A household's phones, PCs and browser tabs, with room to spare; stops one account opening connections without end</summary>
        public const int MaxDevicesPerUser = 20;

        private readonly Lock _lock = new();
        private readonly Dictionary<string, ConnectedDevice> _byConnection = [];

        public bool Register(ConnectedDevice device)
        {
            lock (_lock)
            {
                var stale = _byConnection.Values
                    .Where(x => x.UserId == device.UserId && (x.DeviceId == device.DeviceId || x.ConnectionId == device.ConnectionId))
                    .Select(x => x.ConnectionId)
                    .ToList();

                stale.ForEach(connectionId => _byConnection.Remove(connectionId));

                if (_byConnection.Values.Count(x => x.UserId == device.UserId) >= MaxDevicesPerUser)
                {
                    return false;
                }

                _byConnection[device.ConnectionId] = Copy(device);
                return true;
            }
        }

        public ConnectedDevice? GetByConnection(string connectionId)
        {
            lock (_lock)
            {
                return _byConnection.TryGetValue(connectionId, out var device) ? Copy(device) : null;
            }
        }

        public ConnectedDevice? GetDevice(int userId, string deviceId)
        {
            lock (_lock)
            {
                var device = _byConnection.Values.FirstOrDefault(x => x.UserId == userId && x.DeviceId == deviceId);
                return device == null ? null : Copy(device);
            }
        }

        public ConnectedDevice[] GetDevices(int userId)
        {
            lock (_lock)
            {
                return _byConnection.Values
                    .Where(x => x.UserId == userId)
                    .OrderBy(x => x.ConnectedAt)
                    .Select(Copy)
                    .ToArray();
            }
        }

        public bool Update(string connectionId, Action<ConnectedDevice> change)
        {
            lock (_lock)
            {
                if (!_byConnection.TryGetValue(connectionId, out var device))
                {
                    return false;
                }

                change(device);
                return true;
            }
        }

        public ConnectedDevice? Remove(string connectionId)
        {
            lock (_lock)
            {
                return _byConnection.Remove(connectionId, out var device) ? device : null;
            }
        }

        private static ConnectedDevice Copy(ConnectedDevice device) => new()
        {
            UserId = device.UserId,
            ConnectionId = device.ConnectionId,
            DeviceId = device.DeviceId,
            Name = device.Name,
            Kind = device.Kind,
            CurrentSong = device.CurrentSong,
            IsPlaying = device.IsPlaying,
            PositionSeconds = device.PositionSeconds,
            Volume = device.Volume,
            ConnectedAt = device.ConnectedAt
        };
    }
}
