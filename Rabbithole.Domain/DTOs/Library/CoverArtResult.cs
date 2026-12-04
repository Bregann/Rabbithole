namespace Rabbithole.Domain.DTOs.Library
{
    /// <summary>Cover art proxied from Navidrome. Internal: the controller turns it into the file response</summary>
    public class CoverArtResult
    {
        public required Stream Content { get; init; }
        public required string ContentType { get; init; }
    }
}
