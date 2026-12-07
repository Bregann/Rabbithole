namespace Rabbithole.Domain.DTOs.Navidrome
{
    public class NavidromeLyricsList
    {
        public NavidromeStructuredLyrics[] StructuredLyrics { get; set; } = [];
    }

    /// <summary>One set of lyrics for a song (OpenSubsonic structuredLyrics)</summary>
    public class NavidromeStructuredLyrics
    {
        public string? Lang { get; set; }
        public bool Synced { get; set; }

        /// <summary>Milliseconds to apply to every line: positive shows the lines sooner</summary>
        public int? Offset { get; set; }

        public NavidromeLyricsLine[] Line { get; set; } = [];
    }

    public class NavidromeLyricsLine
    {
        /// <summary>Milliseconds from the start of the song; only set when the lyrics are synced</summary>
        public long? Start { get; set; }

        public string Value { get; set; } = "";
    }
}
