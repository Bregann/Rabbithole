using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Remote.Requests
{
    public class SendRemoteCommandRequest
    {
        public required string TargetDeviceId { get; set; }
        public required RemoteCommandType Type { get; set; }

        /// <summary>For Seek</summary>
        public double? PositionSeconds { get; set; }

        /// <summary>For SetVolume, 0 to 1</summary>
        public double? Volume { get; set; }

        /// <summary>For TransferOut: the device to carry on playing</summary>
        public string? ToDeviceId { get; set; }
    }
}
