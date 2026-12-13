namespace Rabbithole.Domain.DTOs.Feedback
{
    /// <summary>The signed-in user's "Not for me" list, ready to check songs and artists against</summary>
    public class Blocklist
    {
        public HashSet<string> SongIds { get; init; } = [];

        /// <summary>Normalised "artist|title" of each blocked song</summary>
        public HashSet<string> SongKeys { get; init; } = [];

        public HashSet<string> ArtistIds { get; init; } = [];

        /// <summary>Normalised names of the blocked artists</summary>
        public HashSet<string> ArtistNames { get; init; } = [];

        public bool IsEmpty => SongIds.Count == 0 && SongKeys.Count == 0 && ArtistIds.Count == 0 && ArtistNames.Count == 0;
    }
}
