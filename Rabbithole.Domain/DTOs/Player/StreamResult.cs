namespace Rabbithole.Domain.DTOs.Player
{
    /// <summary>A song streamed from Navidrome, with what's needed to pass a Range response through. Internal only</summary>
    public class StreamResult
    {
        public required Stream Content { get; init; }
        public required string ContentType { get; init; }
        public long? ContentLength { get; init; }
        public string? ContentRange { get; init; }
        public bool IsPartial { get; init; }
        public bool AcceptsRanges { get; init; }
    }
}
