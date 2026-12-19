using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Extensions
{
    /// <summary>
    /// Turns artist names and song titles into comparable keys, so a song from another service (ListenBrainz) can be
    /// matched to the library even when the two spell it slightly differently. Only compare names across services through these.
    /// </summary>
    public static partial class StringNormalisationExtensions
    {
        /// <summary>"The Beatles", "Beatles" and "beatles" all become "beatles"; "Simon & Garfunkel" matches "Simon and Garfunkel"</summary>
        public static string NormaliseArtistName(this string name)
        {
            var text = Fold(name).Replace("&", " and ");
            text = Collapse(NonAlphanumeric().Replace(text, " "));

            if (text.StartsWith("the ", StringComparison.Ordinal))
            {
                text = text[4..];
            }

            return text.Replace(" ", "");
        }

        /// <summary>
        /// Drops what doesn't change the song: featured artists and remaster, mono or single-version labels.
        /// "Help! - Remastered 2009" and "Help!" match; "Help! (Live)" doesn't, it's a different recording
        /// </summary>
        public static string NormaliseTitle(this string title)
        {
            var text = Fold(title);
            text = BracketedFeaturing().Replace(text, "");
            text = TrailingFeaturing().Replace(text, "");
            text = BracketedEditionLabel().Replace(text, "");
            text = DashedEditionLabel().Replace(text, "");

            return NonAlphanumeric().Replace(text, "");
        }

        /// <summary>Splits a credit such as "Air & Beth Hirsch" or "Gorillaz feat. Bobby Womack" into its artists, main artist first</summary>
        public static string[] SplitArtistCredit(this string credit)
        {
            return [.. CreditSeparator().Split(credit).Select(x => x.Trim()).Where(x => x.Length > 0)];
        }

        /// <summary>
        /// A credit without its featured or guest artists: "AC/DC feat. Someone" is "AC/DC". Unlike <see cref="SplitArtistCredit"/>,
        /// "&amp;" and commas are kept, so a band such as "Simon &amp; Garfunkel" keeps its whole name
        /// </summary>
        public static string WithoutFeaturedArtists(this string credit)
        {
            var main = CreditFeaturing().Replace(BracketedFeaturing().Replace(credit, ""), "").Trim();
            return main.Length > 0 ? main : credit.Trim();
        }

        /// <summary>Lowercase with accents removed, so "Björk" and "Bjork" compare equal</summary>
        private static string Fold(string value)
        {
            var decomposed = value.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);

            foreach (var character in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(character);
                }
            }

            return builder.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string Collapse(string value) => Whitespace().Replace(value, " ").Trim();

        [GeneratedRegex(@"[^\p{L}\p{N}]+")]
        private static partial Regex NonAlphanumeric();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();

        [GeneratedRegex(@"\s*[\(\[]\s*(feat|ft|featuring|with)\b[^\)\]]*[\)\]]")]
        private static partial Regex BracketedFeaturing();

        [GeneratedRegex(@"\s+(feat|ft|featuring)\.?\s.*$")]
        private static partial Regex TrailingFeaturing();

        [GeneratedRegex(@"\s*[\(\[][^\)\]]*\b(remaster|remastered|single version|album version|radio edit|mono|stereo)\b[^\)\]]*[\)\]]")]
        private static partial Regex BracketedEditionLabel();

        [GeneratedRegex(@"\s+-\s+[^-]*\b(remaster|remastered|single version|album version|radio edit|mono|stereo)\b.*$")]
        private static partial Regex DashedEditionLabel();

        [GeneratedRegex(@"\s+(?:feat\.?|ft\.?|featuring|with|vs\.?)\s.*$", RegexOptions.IgnoreCase)]
        private static partial Regex CreditFeaturing();

        [GeneratedRegex(@"\s+(?:feat\.?|ft\.?|featuring|with|x|vs\.?)\s+|\s*&\s*|\s*,\s*", RegexOptions.IgnoreCase)]
        private static partial Regex CreditSeparator();
    }
}
