namespace Rabbithole.Domain.DTOs.WrapUp
{
    /// <summary>Every listen to songs from one album</summary>
    public class WrapUpAlbumGroup
    {
        public required string Name { get; init; }
        public required string ArtistName { get; init; }
        public required int ListenCount { get; init; }
        public required int Seconds { get; init; }

        /// <summary>The library album id from a listen played in Rabbithole, when there was one</summary>
        public string? AlbumId { get; init; }
    }
}
