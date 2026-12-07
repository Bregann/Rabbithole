using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Lyrics.Responses
{
    public class GetLyricsDto
    {
        public required LyricsSource Source { get; set; }

        /// <summary>Every line has a start time, so the app can follow along with the song</summary>
        public required bool Synced { get; set; }

        /// <summary>LRCLIB knows the song has no words</summary>
        public required bool Instrumental { get; set; }

        /// <summary>Empty when there are no lyrics. Blank lines are gaps (between verses, or an instrumental break)</summary>
        public LyricsLineItem[] Lines { get; set; } = [];
    }

    public class LyricsLineItem
    {
        /// <summary>Null unless the lyrics are synced</summary>
        public long? StartMs { get; set; }

        public required string Text { get; set; }
    }
}
