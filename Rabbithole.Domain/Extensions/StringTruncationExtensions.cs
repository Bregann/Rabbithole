using System.Diagnostics.CodeAnalysis;

namespace Rabbithole.Domain.Extensions
{
    public static class StringTruncationExtensions
    {
        /// <summary>Cut to at most maxLength characters, to fit a database column</summary>
        [return: NotNullIfNotNull(nameof(value))]
        public static string? Truncate(this string? value, int maxLength)
        {
            return value == null || value.Length <= maxLength ? value : value[..maxLength];
        }

        /// <summary>
        /// Cut at a word, with an ellipsis, when the text is longer than maxLength. A word longer than half of
        /// maxLength is cut through, so a long link doesn't leave almost nothing
        /// </summary>
        public static string? TruncateAtWord(this string? text, int maxLength)
        {
            if (text == null || text.Length <= maxLength)
            {
                return text;
            }

            var cut = text[..maxLength];
            var lastSpace = cut.LastIndexOf(' ');
            return $"{(lastSpace > maxLength / 2 ? cut[..lastSpace] : cut).TrimEnd(',', '.', ';', ':', ' ')}...";
        }
    }
}
