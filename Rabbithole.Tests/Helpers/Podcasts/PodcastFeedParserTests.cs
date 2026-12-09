using Rabbithole.Domain.Helpers.Podcasts;

namespace Rabbithole.Tests.Helpers.Podcasts
{
    [TestFixture]
    public class PodcastFeedParserTests
    {
        // A cut-down real-world feed: itunes tags, CDATA HTML, an item with no audio, an item with no guid
        private const string Feed = """
            <?xml version="1.0" encoding="UTF-8"?>
            <rss version="2.0" xmlns:itunes="http://www.itunes.com/dtds/podcast-1.0.dtd" xmlns:content="http://purl.org/rss/1.0/modules/content/">
              <channel>
                <title>Signal &amp; Noise</title>
                <link>https://signal.example.com</link>
                <description><![CDATA[<p>A weekly look at <b>tech</b>.</p><p>No hype.</p>]]></description>
                <itunes:author>Kestrel &amp; Vine</itunes:author>
                <itunes:image href="https://cdn.example.com/art.jpg"/>
                <item>
                  <title>Batteries, explained</title>
                  <guid isPermaLink="false">sn-42</guid>
                  <pubDate>Tue, 02 Dec 2025 10:00:00 +0000</pubDate>
                  <enclosure url="https://cdn.example.com/42.mp3" length="1234" type="audio/mpeg"/>
                  <itunes:duration>1:02:03</itunes:duration>
                  <itunes:season>2</itunes:season>
                  <itunes:episode>42</itunes:episode>
                  <content:encoded><![CDATA[<p>Why they wear out.</p><br/>And what to do&nbsp;about it.]]></content:encoded>
                </item>
                <item>
                  <title>Trailer video</title>
                  <guid>sn-trailer</guid>
                </item>
                <item>
                  <title>The very first one</title>
                  <pubDate>Mon, 01 Jan 2024 08:30:00 GMT</pubDate>
                  <enclosure url="https://cdn.example.com/1.mp3" type="audio/mpeg"/>
                  <itunes:duration>754</itunes:duration>
                  <description>Hello &lt;i&gt;world&lt;/i&gt;</description>
                </item>
              </channel>
            </rss>
            """;

        private PodcastFeedParser _parser = null!;

        [SetUp]
        public void SetUp()
        {
            _parser = new PodcastFeedParser();
        }

        [Test]
        public void Parse_ShouldReadThePodcastsDetails()
        {
            // Act
            var feed = _parser.Parse(Feed);

            // Assert
            Assert.That(feed, Is.Not.Null);
            Assert.That(feed!.Title, Is.EqualTo("Signal & Noise"));
            Assert.That(feed.Author, Is.EqualTo("Kestrel & Vine"));
            Assert.That(feed.Description, Is.EqualTo("A weekly look at tech.\nNo hype."));
            Assert.That(feed.WebsiteUrl, Is.EqualTo("https://signal.example.com/"));
            Assert.That(feed.ImageUrl, Is.EqualTo("https://cdn.example.com/art.jpg"));
        }

        [Test]
        public void Parse_ShouldReadEpisodesWithAudioAndLeaveTheRestOut()
        {
            // Act
            var episodes = _parser.Parse(Feed)!.Episodes;

            // Assert
            Assert.That(episodes, Has.Length.EqualTo(2));
            Assert.That(episodes[0].Guid, Is.EqualTo("sn-42"));
            Assert.That(episodes[0].Title, Is.EqualTo("Batteries, explained"));
            Assert.That(episodes[0].PublishedAt, Is.EqualTo(new DateTime(2025, 12, 2, 10, 0, 0, DateTimeKind.Utc)));
            Assert.That(episodes[0].DurationSeconds, Is.EqualTo(3723));
            Assert.That(episodes[0].AudioUrl, Is.EqualTo("https://cdn.example.com/42.mp3"));
            Assert.That(episodes[0].ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(episodes[0].Description, Is.EqualTo("Why they wear out.\n\nAnd what to do about it."));
        }

        [Test]
        public void Parse_ShouldReadSeasonAndEpisodeNumbersWhenTheFeedHasThem()
        {
            // Act
            var episodes = _parser.Parse(Feed)!.Episodes;

            // Assert
            Assert.That(episodes[0].SeasonNumber, Is.EqualTo(2));
            Assert.That(episodes[0].EpisodeNumber, Is.EqualTo(42));
            Assert.That(episodes[1].SeasonNumber, Is.Null);
            Assert.That(episodes[1].EpisodeNumber, Is.Null);
        }

        [Test]
        public void Parse_WhenAnEpisodeHasNoGuid_ShouldUseItsAudioUrl()
        {
            // Act
            var episode = _parser.Parse(Feed)!.Episodes[1];

            // Assert
            Assert.That(episode.Guid, Is.EqualTo("https://cdn.example.com/1.mp3"));
            Assert.That(episode.PublishedAt, Is.EqualTo(new DateTime(2024, 1, 1, 8, 30, 0, DateTimeKind.Utc)));
            Assert.That(episode.DurationSeconds, Is.EqualTo(754));
            Assert.That(episode.Description, Is.EqualTo("Hello world"));
        }

        [TestCase("<html><body>Not a feed</body></html>")]
        [TestCase("{\"json\": true}")]
        [TestCase("<rss><nochannel/></rss>")]
        public void Parse_WhenTheDocumentIsntAFeed_ShouldReturnNull(string document)
        {
            // Act
            var feed = _parser.Parse(document);

            // Assert
            Assert.That(feed, Is.Null);
        }

        [Test]
        public void Parse_ShouldIgnoreDocumentTypeDefinitions()
        {
            // Arrange: an entity that would expand if DTDs were processed
            const string withDtd = """
                <?xml version="1.0"?>
                <!DOCTYPE rss [<!ENTITY boom "BOOM">]>
                <rss><channel><title>Safe</title></channel></rss>
                """;

            // Act
            var feed = _parser.Parse(withDtd);

            // Assert
            Assert.That(feed?.Title, Is.EqualTo("Safe"));
        }

        [Test]
        public void Parse_ShouldOnlyKeepHttpLinks()
        {
            // Arrange
            const string feed = """
                <rss><channel><title>Links</title><link>javascript:alert(1)</link>
                <item><title>Local</title><enclosure url="file:///etc/passwd" type="audio/mpeg"/></item>
                </channel></rss>
                """;

            // Act
            var parsed = _parser.Parse(feed);

            // Assert
            Assert.That(parsed!.WebsiteUrl, Is.Null);
            Assert.That(parsed.Episodes, Is.Empty);
        }

        [TestCase("3723", 3723)]
        [TestCase("3723.6", 3723)]
        [TestCase("62:03", 3723)]
        [TestCase("01:02:03", 3723)]
        [TestCase("", 0)]
        [TestCase("about an hour", 0)]
        [TestCase("-5", 0)]
        public void ParseDuration_ShouldReadTheFormatsFeedsUse(string value, int expected)
        {
            // Act
            var seconds = PodcastFeedParser.ParseDuration(value);

            // Assert
            Assert.That(seconds, Is.EqualTo(expected));
        }

        [TestCase("42", 42)]
        [TestCase(" 7 ", 7)]
        [TestCase("0", null)]
        [TestCase("-3", null)]
        [TestCase("1.5", null)]
        [TestCase("Bonus", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void ParseNumber_ShouldOnlyReadWholeNumbersAboveZero(string? value, int? expected)
        {
            // Act & Assert
            Assert.That(PodcastFeedParser.ParseNumber(value), Is.EqualTo(expected));
        }

        [TestCase("Tue, 02 Dec 2025 10:00:00 +0000", "2025-12-02T10:00:00")]
        [TestCase("Tue, 02 Dec 2025 10:00:00 GMT", "2025-12-02T10:00:00")]
        [TestCase("Tue, 02 Dec 2025 05:00:00 EST", "2025-12-02T10:00:00")]
        [TestCase("Wed, 02 Dec 2025 10:00:00 +0100", "2025-12-02T09:00:00")]
        [TestCase("02 Dec 2025 10:00:00 +0000", "2025-12-02T10:00:00")]
        [TestCase("2025-12-02T10:00:00Z", "2025-12-02T10:00:00")]
        public void ParseDate_ShouldReadRfc822DatesAsUtc(string value, string expected)
        {
            // Act
            var date = PodcastFeedParser.ParseDate(value);

            // Assert
            Assert.That(date, Is.EqualTo(DateTime.SpecifyKind(DateTime.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc)));
            Assert.That(date!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [TestCase("")]
        [TestCase("sometime last week")]
        public void ParseDate_WhenUnreadable_ShouldReturnNull(string value)
        {
            // Act
            var date = PodcastFeedParser.ParseDate(value);

            // Assert
            Assert.That(date, Is.Null);
        }
    }
}
