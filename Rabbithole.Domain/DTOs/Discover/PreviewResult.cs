namespace Rabbithole.Domain.DTOs.Discover
{
    /// <summary>A track's preview audio. Internal: the controller passes it through to the app</summary>
    public class PreviewResult
    {
        public required Stream Content { get; init; }
        public required string ContentType { get; init; }
        public long? ContentLength { get; init; }
    }
}
