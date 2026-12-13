using Moq;
using Rabbithole.Domain.DTOs.Podcasts;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Podcasts
{
    [TestFixture]
    public class PodcastMediaServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<IPodcastMediaClient> _podcastMediaClient = null!;
        private PodcastMediaService _podcastMediaService = null!;

        protected override Task CustomSetUp()
        {
            _podcastMediaClient = MockFactory.CreatePodcastMediaClient();
            _podcastMediaService = new PodcastMediaService(DbContext, _podcastMediaClient.Object);
            return Task.CompletedTask;
        }

        [TestCase("audio/x-m4a", "audio/x-m4a")]
        [TestCase("application/octet-stream", "audio/mpeg")]
        public async Task StreamEpisode_ShouldPassTheHostsAudioOnWithARealContentType(string hostContentType, string expected)
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            var episode = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-1", DateTime.UtcNow);
            _podcastMediaClient.Setup(x => x.GetAudio(episode.AudioUrl, null))
                .ReturnsAsync(() => new RemoteFile { Content = new MemoryStream([1]), ContentType = hostContentType, ContentLength = 1, AcceptsRanges = true });

            // Act
            var result = await _podcastMediaService.StreamEpisode(episode.Id, null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo(expected));
            Assert.That(result.Value.AcceptsRanges, Is.True);
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task StreamEpisode_WhenTheHostIsDown_ShouldThrowExternalServiceException()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            var episode = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "e-1", DateTime.UtcNow);
            _podcastMediaClient.Setup(x => x.GetAudio(It.IsAny<string>(), It.IsAny<string?>())).ThrowsAsync(new ExternalServiceException("down"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _podcastMediaService.StreamEpisode(episode.Id, null));
        }

        [Test]
        public async Task StreamEpisode_WhenTheEpisodeIsMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _podcastMediaService.StreamEpisode(999, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Episode not found"));
        }

        [Test]
        public async Task GetPodcastImage_WhenThePodcastHasNoArtwork_ShouldReturnNotFound()
        {
            // Act
            var result = await _podcastMediaService.GetPodcastImage(999, 160);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Cover art not found"));
        }
    }
}
