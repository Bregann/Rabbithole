using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>Sorts names the way people number files: "Chapter 2" before "Chapter 10"</summary>
    public static partial class NaturalSortExtensions
    {
        [GeneratedRegex(@"\d+")]
        private static partial Regex Digits();

        public static IEnumerable<T> OrderByNatural<T>(this IEnumerable<T> source, Func<T, string> key) =>
            source.OrderBy(x => ToSortKey(key(x)), StringComparer.OrdinalIgnoreCase);

        /// <summary>Numbers padded to 10 digits, so they compare by value as text</summary>
        public static string ToSortKey(string value) => Digits().Replace(value, match => match.Value.TrimStart('0').PadLeft(10, '0'));
    }
}
