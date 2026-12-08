using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Remote.Requests
{
    public class RegisterDeviceRequest
    {
        /// <summary>Stays the same for an install of the app (kept on the device), so a reconnect replaces the old entry</summary>
        public required string DeviceId { get; set; }
        public required string Name { get; set; }
        public required RemoteDeviceKind Kind { get; set; }
    }
}
