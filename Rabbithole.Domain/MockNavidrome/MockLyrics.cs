using Rabbithole.Domain.DTOs.Navidrome;
using System.Text;

namespace Rabbithole.Domain.MockNavidrome
{
    /// <summary>
    /// Made-up lyrics for the mock library, timed across each song so synced lyrics follow along. Some albums have them in
    /// "Navidrome", one only in the mock LRCLIB, and the rest have none, so every path through the lyrics service shows up.
    /// </summary>
    public static class MockLyrics
    {
        /// <summary>Albums whose songs have synced lyrics in the mock Navidrome</summary>
        public static readonly string[] NavidromeSyncedAlbumIds = ["al-1", "al-2", "al-6"];

        /// <summary>Albums whose songs have plain (unsynced) lyrics in the mock Navidrome</summary>
        public static readonly string[] NavidromePlainAlbumIds = ["al-4"];

        /// <summary>Albums only the mock LRCLIB has lyrics for</summary>
        public static readonly string[] LrclibAlbumIds = ["al-5"];

        /// <summary>Songs the mock LRCLIB knows have no words</summary>
        public static readonly string[] LrclibInstrumentalTitles = ["Photosynthesis", "Seedbank"];

        private static readonly string[] _verses =
        [
            "The kettle's on and the windows hum",
            "Streetlights counting down the night",
            "You left the radio on again",
            "Paper maps on the passenger seat",
            "Rain on the roof like a slow drum",
            "Every road bends back to you",
            "The tide comes in without a sound",
            "We wrote our names in the frost",
            "A hundred miles of quiet road",
            "Your coat still hanging by the door",
            "The last train sighing out of town",
            "Morning spills across the floor",
            "We kept the lights down low",
            "Old songs playing in the hall",
            "Counting stars we couldn't name",
            "Salt in the air and sand in our shoes"
        ];

        private static readonly string[][] _choruses =
        [
            ["Oh, {0}", "Carry me home tonight", "{0}, {0}", "Hold on till the morning light"],
            ["Sing me {0}", "Like you did before", "{0}", "Don't let go anymore"],
            ["And it's {0}", "All the way down", "{0}, my love", "Turning around"]
        ];

        private static readonly string[] _bridge = ["And if the night runs out", "We'll sing it one more time"];

        /// <summary>The song's lines from start to end. Blank lines mark the gaps between sections</summary>
        public static (long StartMs, string Text)[] Lines(NavidromeSong song)
        {
            var hash = StableHash.Of(song.Id);
            var chorus = _choruses[hash % _choruses.Length].Select(x => string.Format(x, song.Title)).ToArray();
            var verseStart = hash % _verses.Length;
            string[][] sections =
            [
                [.. Enumerable.Range(0, 4).Select(i => _verses[(verseStart + i) % _verses.Length])],
                chorus,
                [.. Enumerable.Range(4, 4).Select(i => _verses[(verseStart + i) % _verses.Length])],
                chorus,
                _bridge,
                chorus
            ];

            var endMs = (song.Duration - 6) * 1000L;
            var time = 6000L + (hash % 6000);
            var lines = new List<(long, string)>();

            foreach (var section in sections)
            {
                foreach (var text in section)
                {
                    if (time >= endMs)
                    {
                        return [.. lines];
                    }

                    lines.Add((time, text));
                    time += 4000 + (StableHash.Of(song.Id + time) % 2500);
                }

                lines.Add((time, ""));
                time += 6000 + (StableHash.Of(song.Id + time) % 4000);
            }

            return [.. lines];
        }

        /// <summary>The lines as LRC text, the way LRCLIB sends synced lyrics</summary>
        public static string ToLrc(IEnumerable<(long StartMs, string Text)> lines)
        {
            var lrc = new StringBuilder();

            foreach (var (startMs, text) in lines)
            {
                lrc.Append($"[{startMs / 60000:00}:{startMs / 1000 % 60:00}.{startMs % 1000 / 10:00}] {text}".TrimEnd()).Append('\n');
            }

            return lrc.ToString();
        }
    }
}
