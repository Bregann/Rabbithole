using System.Globalization;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>Reads the lines Rabbithole asks yt-dlp to print (see YtDlpClient's templates) and its error messages</summary>
    public static class YtDlpOutputExtensions
    {
        public const string ProgressPrefix = "[rabbithole-progress] ";
        public const string SavedPrefix = "[rabbithole-saved] ";

        /// <summary>
        /// "downloaded total index count" → how far through the whole download it is, 0 to 1. A single video has no index
        /// or count ("NA"); a size yt-dlp doesn't know is "NA" too. Null for any other line.
        /// </summary>
        public static double? ParseProgress(this string line)
        {
            if (!line.StartsWith(ProgressPrefix, StringComparison.Ordinal))
            {
                return null;
            }

            var parts = line[ProgressPrefix.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length != 4)
            {
                return null;
            }

            var downloaded = ParseNumber(parts[0]);
            var total = ParseNumber(parts[1]);
            var index = ParseNumber(parts[2]) ?? 1;
            var count = ParseNumber(parts[3]) ?? 1;

            if (count < 1 || index < 1)
            {
                return null;
            }

            var current = downloaded != null && total is > 0 ? Math.Clamp(downloaded.Value / total.Value, 0, 1) : 0;
            return Math.Clamp((Math.Min(index, count) - 1 + current) / count, 0, 1);
        }

        public static bool IsSavedLine(this string line) => line.StartsWith(SavedPrefix, StringComparison.Ordinal);

        /// <summary>yt-dlp's first "ERROR:" line without the prefix (and the "[youtube] id:" in front of most), or null</summary>
        public static string? FirstError(this string standardError)
        {
            var line = standardError
                .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(x => x.StartsWith("ERROR:", StringComparison.Ordinal));

            if (line == null)
            {
                return null;
            }

            var message = line["ERROR:".Length..].Trim();

            // "[youtube] dQw4w9WgXcQ: Video unavailable" → "Video unavailable"
            if (message.StartsWith('[') && message.IndexOf("]", StringComparison.Ordinal) is var end and > 0)
            {
                var rest = message[(end + 1)..].Trim();
                var colon = rest.IndexOf(": ", StringComparison.Ordinal);
                message = colon > 0 && !rest[..colon].Contains(' ') ? rest[(colon + 2)..] : rest;
            }

            return message.Length > 900 ? message[..900] : message;
        }

        private static double? ParseNumber(string value) =>
            double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
    }
}
