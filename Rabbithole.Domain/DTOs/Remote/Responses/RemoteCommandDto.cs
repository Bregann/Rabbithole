using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Remote.Responses
{
    /// <summary>A command forwarded to the device it's for</summary>
    public class RemoteCommandDto
    {
        public required RemoteCommandType Type { get; set; }

        /// <summary>The device that sent it</summary>
        public required string FromDeviceId { get; set; }

        public double? PositionSeconds { get; set; }
        public double? Volume { get; set; }
        public string? ToDeviceId { get; set; }
    }
}
