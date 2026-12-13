using Rabbithole.Domain.DTOs.Remote.Requests;
using Rabbithole.Domain.DTOs.Remote.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Remote
{
    /// <summary>
    /// Remote control between a user's own devices: which are connected, what each is playing, and commands from one
    /// to another. Called from the SignalR hub, which identifies devices by their connection
    /// </summary>
    public interface IRemoteControlService
    {
        /// <summary>
        /// Adds the device on this connection to the user's devices and tells the others. The user id comes from the
        /// hub's own connection, as IHttpContextAccessor isn't reliable inside SignalR
        /// </summary>
        Task<Result<GetRemoteDevicesDto>> RegisterDevice(int userId, string connectionId, RegisterDeviceRequest request);

        /// <summary>Records what the device on this connection is playing and tells the user's other devices</summary>
        Task<Result> UpdateDeviceState(string connectionId, UpdateDeviceStateRequest request);

        /// <summary>Passes a command from the device on this connection to another of the same user's devices</summary>
        Task<Result> SendCommand(string connectionId, SendRemoteCommandRequest request);

        /// <summary>Forgets the device on a closed connection and tells the user's other devices</summary>
        Task DisconnectDevice(string connectionId);
    }
}
