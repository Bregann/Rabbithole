namespace Rabbithole.Domain.DTOs.Discover
{
    /// <summary>A song from another service to look for in the library</summary>
    public class SongMatchQuery
    {
        public required string Title { get; init; }

        /// <summary>The whole credit, e.g. "Air & Beth Hirsch"</summary>
        public required string ArtistCredit { get; init; }

        /// <summary>The credited artists one by one, main artist first</summary>
        public string[] ArtistNames { get; init; } = [];

        /// <summary>The MusicBrainz recording id, which matches the library song exactly when its file is tagged with one</summary>
        public string? RecordingMbid { get; init; }
    }
}
