using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class MediaIdExtensionsTests
    {
        [Test]
        public void ToEpisodeMediaId_ShouldRoundTrip()
        {
            // Act
            var mediaId = 42.ToEpisodeMediaId();

            // Assert
            Assert.That(mediaId, Is.EqualTo("episode-42"));
            Assert.That(mediaId.TryGetEpisodeId(out var episodeId), Is.True);
            Assert.That(episodeId, Is.EqualTo(42));
            Assert.That(mediaId.IsSpokenWordMediaId(), Is.True);
        }

        [Test]
        public void ToPodcastCoverArtId_ShouldRoundTrip()
        {
            // Act
            var coverArtId = 7.ToPodcastCoverArtId();

            // Assert
            Assert.That(coverArtId, Is.EqualTo("podcast-7"));
            Assert.That(coverArtId.TryGetPodcastCoverId(out var podcastId), Is.True);
            Assert.That(podcastId, Is.EqualTo(7));
        }

        [Test]
        public void ToAudiobookPartMediaId_ShouldRoundTrip()
        {
            // Act
            var mediaId = 40.ToAudiobookPartMediaId();

            // Assert
            Assert.That(mediaId, Is.EqualTo("bookpart-40"));
            Assert.That(mediaId.TryGetAudiobookPartId(out var fileId), Is.True);
            Assert.That(fileId, Is.EqualTo(40));
            Assert.That(mediaId.IsSpokenWordMediaId(), Is.True);
            Assert.That(mediaId.TryGetEpisodeId(out _), Is.False);
        }

        [Test]
        public void ToAudiobookCoverArtId_ShouldRoundTrip()
        {
            // Act
            var coverArtId = 5.ToAudiobookCoverArtId();

            // Assert
            Assert.That(coverArtId, Is.EqualTo("audiobook-5"));
            Assert.That(coverArtId.TryGetAudiobookCoverId(out var audiobookId), Is.True);
            Assert.That(audiobookId, Is.EqualTo(5));
            Assert.That(coverArtId.IsSpokenWordMediaId(), Is.False);
        }

        [TestCase("al-1")]
        [TestCase("5a7f9c2d3e4b")]
        [TestCase("episode-")]
        [TestCase("episode-abc")]
        [TestCase("episode-0")]
        [TestCase("episode--3")]
        [TestCase("episode-3 ")]
        [TestCase("podcast-3")]
        [TestCase("audiobook-3")]
        [TestCase("bookpart-0")]
        public void TryGetEpisodeId_ForAnythingElse_ShouldBeFalse(string id)
        {
            // Act & Assert
            Assert.That(id.TryGetEpisodeId(out _), Is.False);
            Assert.That(id.IsSpokenWordMediaId(), Is.False);
        }
    }
}
