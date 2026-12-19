namespace Rabbithole.Domain.DTOs.Stations
{
    /// <summary>A spoken line from the voice service. Internal only</summary>
    public class HostSpeech
    {
        public required byte[] Data { get; init; }
        public required string ContentType { get; init; }
        public required int DurationSeconds { get; init; }
    }
}
