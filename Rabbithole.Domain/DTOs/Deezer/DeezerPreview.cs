namespace Rabbithole.Domain.DTOs.Deezer
{
    /// <summary>A track's 30-second preview audio, passed through to the app. Whoever consumes Content disposes it</summary>
    public class DeezerPreview
    {
        public required Stream Content { get; init; }
        public required string ContentType { get; init; }
        public long? ContentLength { get; init; }
    }
}
