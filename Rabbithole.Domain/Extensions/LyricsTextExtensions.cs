using Rabbithole.Domain.DTOs.Lyrics.Responses;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>Turns lyrics text (LRC, or plain lines) into the lines the API returns</summary>
    public static partial class LyricsTextExtensions
    {
        /// <summary>
        /// Reads LRC: "[mm:ss.xx] words" lines, sorted by time. A line can carry several times (a repeated chorus).
        /// Metadata tags ([ar:...]) are skipped and an [offset:ms] tag is applied. Empty when nothing has a time.
        /// </summary>
        public static LyricsLineItem[] ParseLrc(this string lrc)
        {
            var lines = new List<LyricsLineItem>();
            var offsetMs = 0L;

            foreach (var rawLine in SplitLines(lrc))
            {
                var line = rawLine.Trim();
                var offset = OffsetTag().Match(line);

                if (offset.Success)
                {
                    offsetMs = long.Parse(offset.Groups[1].Value, CultureInfo.InvariantCulture);
                    continue;
                }

                var times = new List<long>();
                var position = 0;
                Match match;

                while ((match = TimeTag().Match(line, position)).Success && match.Index == position)
                {
                    times.Add(ToMilliseconds(match));
                    position += match.Length;
                }

                var text = line[position..].Trim();
                lines.AddRange(times.Select(start => new LyricsLineItem { StartMs = start, Text = text }));
            }

            // A positive offset shows the lines sooner
            return [.. lines
                .Select(x => new LyricsLineItem { StartMs = Math.Max(0, x.StartMs!.Value - offsetMs), Text = x.Text })
                .OrderBy(x => x.StartMs)];
        }

        /// <summary>One line per line of text, with runs of blank lines (between verses) kept as a single blank line</summary>
        public static LyricsLineItem[] ParsePlainLyrics(this string text)
        {
            var lines = new List<LyricsLineItem>();

            foreach (var rawLine in SplitLines(text.Trim()))
            {
                var line = rawLine.Trim();

                if (line.Length == 0 && (lines.Count == 0 || lines[^1].Text.Length == 0))
                {
                    continue;
                }

                lines.Add(new LyricsLineItem { Text = line });
            }

            return [.. lines];
        }

        private static string[] SplitLines(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        /// <summary>The fraction is hundredths in most files, but tenths and thousandths turn up too</summary>
        private static long ToMilliseconds(Match match)
        {
            var minutes = long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            var seconds = long.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            var fraction = match.Groups[3].Success ? match.Groups[3].Value : "0";
            var milliseconds = long.Parse(fraction.PadRight(3, '0')[..3], CultureInfo.InvariantCulture);
            return ((minutes * 60) + seconds) * 1000 + milliseconds;
        }

        [GeneratedRegex(@"\[(\d+):(\d{1,2})(?:[.:](\d{1,3}))?\]")]
        private static partial Regex TimeTag();

        [GeneratedRegex(@"^\[offset:\s*([+-]?\d+)\s*\]$", RegexOptions.IgnoreCase)]
        private static partial Regex OffsetTag();
    }
}
