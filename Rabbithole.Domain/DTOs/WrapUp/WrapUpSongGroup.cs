namespace Rabbithole.Domain.DTOs.WrapUp
{
    /// <summary>Every listen to one song, however each source spelled it</summary>
    public class WrapUpSongGroup
    {
        public required string Title { get; init; }
        public required string ArtistName { get; init; }
        public string? AlbumName { get; init; }
        public required int ListenCount { get; init; }
        public required int Seconds { get; init; }

        /// <summary>The library song id from a listen played in Rabbithole, when there was one</summary>
        public string? SongId { get; init; }

        public string? RecordingMbid { get; init; }
    }
}
