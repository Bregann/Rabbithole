using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.MockPodcasts;

namespace Rabbithole.Tests.MockPodcasts
{
    [TestFixture]
    public class MockPodcastClientsTests
    {
        private static readonly MockPodcast _podcast = MockPodcastData.Podcasts[0];

        [Test]
        public async Task GetFeed_ForAMockPodcast_ShouldListItsEpisodesNewestFirst()
        {
            // Act
            var feed = await new MockPodcastFeedClient(TimeProvider.System).GetFeed(_podcast.FeedUrl);

            // Assert
            Assert.That(feed?.Title, Is.EqualTo(_podcast.Title));
            Assert.That(feed!.ImageUrl, Is.EqualTo(_podcast.ImageUrl));
            Assert.That(feed.Episodes, Has.Length.EqualTo(_podcast.EpisodeTitles.Length));
            Assert.That(feed.Episodes.Select(x => x.PublishedAt), Is.Ordered.Descending);
            Assert.That(feed.Episodes.Select(x => x.Guid), Is.Unique);
        }

        [Test]
        public async Task GetFeed_ForAnyOtherLink_ShouldReturnNull()
        {
            // Act
            var feed = await new MockPodcastFeedClient(TimeProvider.System).GetFeed("https://example.com/not-a-podcast.xml");

            // Assert
            Assert.That(feed, Is.Null);
        }

        [Test]
        public async Task GetAudio_ShouldServeTheRangeAskedFor()
        {
            // Arrange
            var client = new MockPodcastMediaClient();

            // Act
            var file = await client.GetAudio(_podcast.AudioUrl(1), "bytes=0-99");

            // Assert
            Assert.That(file, Is.Not.Null);
            Assert.That(file!.ContentType, Is.EqualTo("audio/wav"));
            Assert.That(file.ContentLength, Is.EqualTo(100));
            Assert.That(file.IsPartial, Is.True);
            Assert.That(file.ContentRange, Does.StartWith("bytes 0-99/"));
            await file.Content.DisposeAsync();
        }

        [Test]
        public async Task GetAudio_ForAnUnknownEpisode_ShouldReturnNull()
        {
            // Act
            var file = await new MockPodcastMediaClient().GetAudio("https://media.mock.rabbithole/nope/1.wav", null);

            // Assert
            Assert.That(file, Is.Null);
        }

        [Test]
        public async Task GetImage_ShouldReturnArtworkThatCanBeResized()
        {
            // Act
            var image = await new MockPodcastMediaClient().GetImage(_podcast.ImageUrl);

            // Assert
            Assert.That(image, Is.Not.Null);
            Assert.That(new ImageResizeHelper().ResizeToSquareJpeg(image!.Data, 160), Is.Not.Null);
        }

        [TestCase("long way", 1)]
        [TestCase("podcast", 4)]
        [TestCase("nothing like this", 0)]
        public async Task Search_ShouldFindTheMockPodcastsByTitle(string term, int expected)
        {
            // Act
            var results = await new MockPodcastSearchClient().Search(term, 25);

            // Assert
            Assert.That(results, Has.Length.EqualTo(expected));
            Assert.That(results!.All(x => x.FeedUrl != null), Is.True);
        }
    }
}
