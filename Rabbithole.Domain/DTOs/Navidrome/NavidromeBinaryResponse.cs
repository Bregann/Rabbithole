namespace Rabbithole.Domain.DTOs.Navidrome
{
    /// <summary>
    /// A binary reply (stream or cover art) passed straight through to our caller. Whoever consumes Content disposes it.
    /// </summary>
    public class NavidromeBinaryResponse
    {
        public required Stream Content { get; init; }
        public required string ContentType { get; init; }
        public long? ContentLength { get; init; }

        /// <summary>Set when Navidrome answered a Range request with 206 Partial Content</summary>
        public string? ContentRange { get; init; }
        public bool IsPartial { get; init; }
        public bool AcceptsRanges { get; init; }
    }
}
