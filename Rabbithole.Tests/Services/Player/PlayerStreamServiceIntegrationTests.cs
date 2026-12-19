using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Podcasts;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Domain.Services.Stations;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Player
{
    [TestFixture]
    public class PlayerStreamServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private Mock<IPodcastMediaClient> _podcastMediaClient = null!;
        private TestAudioFolder _audiobooks = null!;
        private PlayerStreamService _playerStreamService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _podcastMediaClient = MockFactory.CreatePodcastMediaClient();
            _audiobooks = new TestAudioFolder();
            _playerStreamService = new PlayerStreamService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object, new PodcastMediaService(DbContext, _podcastMediaClient.Object),
                new AudiobookMediaService(DbContext, MockFactory.CreateAudiobookPathHelper(_audiobooks.Root), new LocalFileStreamer()),
                new StationClipMediaService(DbContext, new Mock<IStationClipGenerationService>().Object, TimeProvider.System));
        }

        [TearDown]
        public void DisposeAudioFolder()
        {
            _audiobooks.Dispose();
        }

        [TestCase(StreamQuality.High, 320, "mp3")]
        [TestCase(StreamQuality.Medium, 192, "mp3")]
        [TestCase(StreamQuality.Low, 128, "mp3")]
        [TestCase(StreamQuality.Original, 0, null)]
        public async Task Stream_ShouldAskForTheQualitysBitRateAndPassTheRangeThrough(StreamQuality quality, int expectedBitRate, string? expectedFormat)
        {
            // Arrange
            _navidromeClient.Setup(x => x.Stream(It.IsAny<NavidromeCredentials>(), "s-1", expectedBitRate, expectedFormat, "bytes=100-"))
                .ReturnsAsync(() => new NavidromeBinaryResponse
                {
                    Content = new MemoryStream([1, 2, 3]),
                    ContentType = "audio/mpeg",
                    ContentLength = 3,
                    ContentRange = "bytes 100-102/103",
                    IsPartial = true,
                    AcceptsRanges = true
                });

            // Act
            var result = await _playerStreamService.Stream("s-1", quality, "bytes=100-");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentLength, Is.EqualTo(3));
            Assert.That(result.Value.ContentRange, Is.EqualTo("bytes 100-102/103"));
            Assert.That(result.Value.IsPartial, Is.True);
            Assert.That(result.Value.AcceptsRanges, Is.True);
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task Stream_WhenSongMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playerStreamService.Stream("missing", StreamQuality.High, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Song not found"));
        }

        [Test]
        public async Task Stream_ForAnEpisode_ShouldStreamItFromItsHostWithTheFeedsContentType()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            var episode = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "ep-1", DateTime.UtcNow);
            _podcastMediaClient.Setup(x => x.GetAudio("https://media.example.com/ep-1.mp3", "bytes=5-"))
                .ReturnsAsync(() => new RemoteFile { Content = new MemoryStream([1, 2]), ContentType = "application/octet-stream", ContentLength = 2, ContentRange = "bytes 5-6/7", IsPartial = true, AcceptsRanges = true });

            // Act
            var result = await _playerStreamService.Stream(episode.Id.ToEpisodeMediaId(), StreamQuality.Low, "bytes=5-");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentRange, Is.EqualTo("bytes 5-6/7"));
            Assert.That(result.Value.IsPartial, Is.True);
            _navidromeClient.Verify(x => x.Stream(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task Stream_ForAnEpisodeItsHostNoLongerHas_ShouldReturnNotFound()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            var episode = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "ep-1", DateTime.UtcNow);

            // Act
            var result = await _playerStreamService.Stream(episode.Id.ToEpisodeMediaId(), StreamQuality.Original, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("This episode is no longer available"));
        }

        [Test]
        public async Task Stream_ForAnEpisodeNotInTheDatabase_ShouldReturnNotFound()
        {
            // Act
            var result = await _playerStreamService.Stream("episode-999", StreamQuality.Original, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Episode not found"));
        }

        [Test]
        public async Task Stream_ForAnAudiobookPart_ShouldStreamItFromTheFolderUntranscoded()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);
            var file = book.Files.Single();
            _audiobooks.WriteFile(file.RelativePath, [1, 2, 3, 4, 5]);

            // Act
            var result = await _playerStreamService.Stream(file.Id.ToAudiobookPartMediaId(), StreamQuality.Low, "bytes=2-");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentRange, Is.EqualTo("bytes 2-4/5"));
            await result.Value.Content.DisposeAsync();
            _navidromeClient.Verify(x => x.Stream(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
        }

        [Test]
        public async Task Stream_ForAnAudiobookPartNotInTheDatabase_ShouldReturnNotFound()
        {
            // Act
            var result = await _playerStreamService.Stream(999.ToAudiobookPartMediaId(), StreamQuality.Original, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Audiobook not found"));
        }

        [Test]
        public async Task Stream_ForAHostClip_ShouldStreamItsAudioFromTheDatabase()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, audio: [1, 2, 3, 4, 5]);

            // Act
            var result = await _playerStreamService.Stream(clip.Id.ToHostClipMediaId(), StreamQuality.Low, "bytes=1-2");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentRange, Is.EqualTo("bytes 1-2/5"));
            await result.Value.Content.DisposeAsync();
            _navidromeClient.Verify(x => x.Stream(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
        }
    }
}
