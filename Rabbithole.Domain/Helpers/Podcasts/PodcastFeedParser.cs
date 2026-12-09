using Rabbithole.Domain.DTOs.Rss;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Rabbithole.Domain.Helpers.Podcasts
{
    /// <summary>
    /// Reads a podcast's RSS feed, with Apple's itunes: tags, which most podcasts use for their artwork, author and
    /// durations. Items with no audio (announcements, video-only) are left out
    /// </summary>
    public partial class PodcastFeedParser : IPodcastFeedParser
    {
        private const int MaxDescriptionLength = 10000;

        private static readonly XNamespace _itunes = "http://www.itunes.com/dtds/podcast-1.0.dtd";
        private static readonly XNamespace _content = "http://purl.org/rss/1.0/modules/content/";

        // RFC 822 dates use names for some zones, which .NET doesn't read
        private static readonly Dictionary<string, string> _zones = new(StringComparer.OrdinalIgnoreCase)
        {
            ["GMT"] = "+00:00",
            ["UT"] = "+00:00",
            ["UTC"] = "+00:00",
            ["Z"] = "+00:00",
            ["EST"] = "-05:00",
            ["EDT"] = "-04:00",
            ["CST"] = "-06:00",
            ["CDT"] = "-05:00",
            ["MST"] = "-07:00",
            ["MDT"] = "-06:00",
            ["PST"] = "-08:00",
            ["PDT"] = "-07:00",
            ["BST"] = "+01:00",
            ["CET"] = "+01:00",
            ["CEST"] = "+02:00"
        };

        public RssFeed? Parse(string xml)
        {
            XDocument document;

            try
            {
                // No DTDs: a feed has no need of them, and they're how XML bombs work
                using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
                document = XDocument.Load(reader);
            }
            catch (XmlException)
            {
                return null;
            }

            var channel = document.Root?.Name.LocalName == "rss" ? document.Root.Element("channel") : null;

            if (channel == null)
            {
                return null;
            }

            return new RssFeed
            {
                Title = Clean(channel.Element("title")?.Value) ?? "Untitled podcast",
                Author = Clean(channel.Element(_itunes + "author")?.Value) ?? Clean(channel.Element("managingEditor")?.Value),
                Description = ToPlainText(channel.Element("description")?.Value ?? channel.Element(_itunes + "summary")?.Value),
                WebsiteUrl = AbsoluteUrl(channel.Element("link")?.Value),
                ImageUrl = AbsoluteUrl(channel.Element(_itunes + "image")?.Attribute("href")?.Value ?? channel.Element("image")?.Element("url")?.Value),
                Episodes = [.. channel.Elements("item").Select(ToEpisode).OfType<RssEpisode>()]
            };
        }

        private static RssEpisode? ToEpisode(XElement item)
        {
            var enclosure = item.Element("enclosure");
            var audioUrl = AbsoluteUrl(enclosure?.Attribute("url")?.Value);

            if (audioUrl == null)
            {
                return null;
            }

            return new RssEpisode
            {
                Guid = Clean(item.Element("guid")?.Value) ?? audioUrl,
                Title = Clean(item.Element("title")?.Value) ?? Clean(item.Element(_itunes + "title")?.Value) ?? "Untitled episode",
                Description = ToPlainText(item.Element(_content + "encoded")?.Value ?? item.Element("description")?.Value ?? item.Element(_itunes + "summary")?.Value),
                PublishedAt = ParseDate(item.Element("pubDate")?.Value),
                DurationSeconds = ParseDuration(item.Element(_itunes + "duration")?.Value),
                AudioUrl = audioUrl,
                ContentType = Clean(enclosure?.Attribute("type")?.Value),
                SeasonNumber = ParseNumber(item.Element(_itunes + "season")?.Value),
                EpisodeNumber = ParseNumber(item.Element(_itunes + "episode")?.Value)
            };
        }

        /// <summary>A season or episode number: a whole number above 0, or null</summary>
        public static int? ParseNumber(string? value)
        {
            return int.TryParse(value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0 ? number : null;
        }

        /// <summary>"1:02:03", "62:03" or plain seconds ("3723", "3723.5"); 0 when it's anything else</summary>
        public static int ParseDuration(string? value)
        {
            var text = value?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            if (!text.Contains(':'))
            {
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) && seconds > 0 ? (int)seconds : 0;
            }

            var total = 0.0;

            foreach (var part in text.Split(':'))
            {
                if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || number < 0)
                {
                    return 0;
                }

                total = (total * 60) + number;
            }

            return (int)total;
        }

        /// <summary>RFC 822 dates as feeds write them, in UTC. The day name is dropped, since feeds get it wrong surprisingly often</summary>
        public static DateTime? ParseDate(string? value)
        {
            var text = value?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            text = DayName().Replace(text, "");
            text = NamedZone().Replace(text, match => _zones.TryGetValue(match.Groups[1].Value, out var offset) ? $" {offset}" : match.Value);
            text = CompactOffset().Replace(text, " $1:$2");

            return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
                ? parsed.UtcDateTime
                : null;
        }

        private static string? ToPlainText(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return null;
            }

            var text = LineBreak().Replace(html, "\n");
            text = Tag().Replace(text, "");
            text = WebUtility.HtmlDecode(text);
            text = Spaces().Replace(text, " ");
            text = SpaceAroundNewline().Replace(text, "\n");
            text = BlankLines().Replace(text, "\n\n").Trim();

            if (text.Length == 0)
            {
                return null;
            }

            return text.Truncate(MaxDescriptionLength);
        }

        private static string? Clean(string? value)
        {
            var text = value == null ? null : Spaces().Replace(WebUtility.HtmlDecode(value), " ").Trim();
            return string.IsNullOrEmpty(text) ? null : text;
        }

        /// <summary>Only http and https: anything else can't be fetched, and shouldn't be</summary>
        private static string? AbsoluteUrl(string? value)
        {
            return Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                ? uri.AbsoluteUri
                : null;
        }

        [GeneratedRegex(@"^[A-Za-z]{3,9},\s*")]
        private static partial Regex DayName();

        [GeneratedRegex(@"\s([A-Za-z]{1,4})$")]
        private static partial Regex NamedZone();

        [GeneratedRegex(@"\s([+-]\d{2})(\d{2})$")]
        private static partial Regex CompactOffset();

        [GeneratedRegex(@"<\s*(br|/p|/div|/li|/h\d)\s*/?\s*>", RegexOptions.IgnoreCase)]
        private static partial Regex LineBreak();

        [GeneratedRegex("<[^>]*>")]
        private static partial Regex Tag();

        // Includes the non-breaking space, which &nbsp; decodes to
        [GeneratedRegex(@"[ \t\r\f\v\u00A0]+")]
        private static partial Regex Spaces();

        [GeneratedRegex(@" ?\n ?")]
        private static partial Regex SpaceAroundNewline();

        [GeneratedRegex(@"\n{3,}")]
        private static partial Regex BlankLines();
    }
}
