namespace Rabbithole.Domain.DTOs.WrapUp
{
    /// <summary>Every listen to one artist</summary>
    public class WrapUpArtistGroup
    {
        public required string Name { get; init; }
        public required int ListenCount { get; init; }
        public required int Seconds { get; init; }

        /// <summary>The library artist id from a listen played in Rabbithole, when there was one</summary>
        public string? ArtistId { get; init; }
    }
}
