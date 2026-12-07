namespace Rabbithole.Domain.DTOs.Lrclib
{
    /// <summary>A song from LRCLIB's /api/get</summary>
    public class LrclibTrack
    {
        public long Id { get; set; }
        public string? TrackName { get; set; }
        public string? ArtistName { get; set; }
        public string? AlbumName { get; set; }
        public double? Duration { get; set; }
        public bool Instrumental { get; set; }
        public string? PlainLyrics { get; set; }

        /// <summary>LRC text: one "[mm:ss.xx] words" line per line of the song</summary>
        public string? SyncedLyrics { get; set; }
    }
}
