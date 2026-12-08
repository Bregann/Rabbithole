using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Remote.Requests;
using Rabbithole.Domain.DTOs.Remote.Responses;
using Rabbithole.Domain.Interfaces.Api.Remote;
using System.Security.Claims;

namespace Rabbithole.Core.Hubs
{
    /// <summary>
    /// The live connection for remote control between a user's devices. Thin like a controller: one service call per
    /// method, and a failed Result becomes a HubException carrying its (user-safe) error
    /// </summary>
    [Authorize]
    public class RemoteHub(IRemoteControlService remoteControlService) : Hub
    {
        public const string Path = "/hubs/remote";

        public static string UserGroup(int userId) => $"user-{userId}";

        public override async Task OnConnectedAsync()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(UserId));
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await remoteControlService.DisconnectDevice(Context.ConnectionId);
            await base.OnDisconnectedAsync(exception);
        }

        public async Task<GetRemoteDevicesDto> RegisterDevice(RegisterDeviceRequest request)
        {
            var result = await remoteControlService.RegisterDevice(UserId, Context.ConnectionId, request);
            return result.ToHubResult();
        }

        public async Task UpdateDeviceState(UpdateDeviceStateRequest request)
        {
            var result = await remoteControlService.UpdateDeviceState(Context.ConnectionId, request);
            result.EnsureHubSuccess();
        }

        public async Task SendCommand(SendRemoteCommandRequest request)
        {
            var result = await remoteControlService.SendCommand(Context.ConnectionId, request);
            result.EnsureHubSuccess();
        }

        // [Authorize] guarantees the claim, as with IUserContextHelper on controllers
        private int UserId => int.Parse(Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? throw new InvalidOperationException("No signed-in user on this connection"));
    }
}
