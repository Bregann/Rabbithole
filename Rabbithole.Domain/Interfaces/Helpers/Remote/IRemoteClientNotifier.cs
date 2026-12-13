using Rabbithole.Domain.DTOs.Remote.Responses;

namespace Rabbithole.Domain.Interfaces.Helpers.Remote
{
    /// <summary>Pushes remote control messages to connected devices (implemented over SignalR in Rabbithole.Core)</summary>
    public interface IRemoteClientNotifier
    {
        /// <summary>Sends the user's device list to every one of their connected devices</summary>
        Task SendDevices(int userId, GetRemoteDevicesDto devices);

        /// <summary>Sends a command to one connection</summary>
        Task SendCommand(string connectionId, RemoteCommandDto command);
    }
}
