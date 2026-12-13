namespace Rabbithole.Domain.DTOs.Podcasts
{
    /// <summary>An episode's audio from wherever the podcast hosts it, passed through as it arrives. Internal only</summary>
    public class RemoteFile
    {
        public required Stream Content { get; init; }
        public required string ContentType { get; init; }
        public long? ContentLength { get; init; }

        /// <summary>Set when the host answered a Range request with 206 Partial Content</summary>
        public string? ContentRange { get; init; }
        public bool IsPartial { get; init; }
        public bool AcceptsRanges { get; init; }
    }
}
