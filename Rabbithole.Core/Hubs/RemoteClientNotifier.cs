using Microsoft.AspNetCore.SignalR;
using Rabbithole.Domain.DTOs.Remote.Responses;
using Rabbithole.Domain.Interfaces.Helpers.Remote;

namespace Rabbithole.Core.Hubs
{
    /// <summary>Sends remote control messages through the RemoteHub. Lives here, not in Domain, because it needs the hub's type</summary>
    public class RemoteClientNotifier(IHubContext<RemoteHub> hubContext) : IRemoteClientNotifier
    {
        public const string DevicesChanged = "DevicesChanged";
        public const string Command = "Command";

        public Task SendDevices(int userId, GetRemoteDevicesDto devices) =>
            hubContext.Clients.Group(RemoteHub.UserGroup(userId)).SendAsync(DevicesChanged, devices);

        public Task SendCommand(string connectionId, RemoteCommandDto command) =>
            hubContext.Clients.Client(connectionId).SendAsync(Command, command);
    }
}
