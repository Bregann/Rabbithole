using Rabbithole.Domain.DTOs.Remote;

namespace Rabbithole.Domain.Interfaces.Helpers.Remote
{
    /// <summary>
    /// The devices connected for remote control, per user. Held in memory by one API instance: a restart drops every
    /// connection, and each device registers again when it reconnects
    /// </summary>
    public interface IRemoteDeviceRegistry
    {
        /// <summary>Adds the device, replacing an older connection with the same device id. False when the user has too many devices connected</summary>
        bool Register(ConnectedDevice device);

        /// <summary>The device on this connection, or null when it hasn't registered</summary>
        ConnectedDevice? GetByConnection(string connectionId);

        /// <summary>The user's device with this id, or null when it isn't connected</summary>
        ConnectedDevice? GetDevice(int userId, string deviceId);

        /// <summary>The user's devices, oldest connection first</summary>
        ConnectedDevice[] GetDevices(int userId);

        /// <summary>Applies the change to the device on this connection. False when it hasn't registered</summary>
        bool Update(string connectionId, Action<ConnectedDevice> change);

        /// <summary>Removes the device on this connection, returning it, or null when there was none</summary>
        ConnectedDevice? Remove(string connectionId);
    }
}
