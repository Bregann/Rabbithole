using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Interfaces.Helpers.Http;
using System.Globalization;
using System.Net.Http.Headers;

namespace Rabbithole.Domain.Helpers.Http
{
    /// <summary>
    /// Serves a file from disk the way the stream endpoint passes on Navidrome's responses: whole, or the one byte range
    /// asked for (players seek with Range requests). A range it can't satisfy gets the whole file, which every player handles
    /// </summary>
    public class LocalFileStreamer : ILocalFileStreamer
    {
        public StreamResult? Open(string fullPath, string contentType, string? range)
        {
            FileStream file;

            try
            {
                file = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                return null;
            }

            var length = file.Length;
            var requested = ParseRange(range, length);

            if (requested == null)
            {
                return new StreamResult { Content = file, ContentType = contentType, ContentLength = length, AcceptsRanges = true };
            }

            var (start, end) = requested.Value;
            file.Seek(start, SeekOrigin.Begin);

            return new StreamResult
            {
                Content = new BoundedStream(file, end - start + 1),
                ContentType = contentType,
                ContentLength = end - start + 1,
                ContentRange = $"bytes {start.ToString(CultureInfo.InvariantCulture)}-{end.ToString(CultureInfo.InvariantCulture)}/{length.ToString(CultureInfo.InvariantCulture)}",
                IsPartial = true,
                AcceptsRanges = true
            };
        }

        /// <summary>The first range in the header, clamped to the file. Null for no header, a bad one, or one past the end</summary>
        public static (long Start, long End)? ParseRange(string? header, long length)
        {
            if (string.IsNullOrWhiteSpace(header) || length == 0 || !RangeHeaderValue.TryParse(header, out var parsed)
                || !parsed.Unit.Equals("bytes", StringComparison.OrdinalIgnoreCase) || parsed.Ranges.Count == 0)
            {
                return null;
            }

            var first = parsed.Ranges.First();
            long start, end;

            if (first.From == null)
            {
                // bytes=-500: the last 500 bytes
                var suffix = Math.Min(first.To ?? 0, length);
                start = length - suffix;
                end = length - 1;
            }
            else
            {
                start = first.From.Value;
                end = Math.Min(first.To ?? length - 1, length - 1);
            }

            return start >= length || start > end ? null : (start, end);
        }
    }
}
