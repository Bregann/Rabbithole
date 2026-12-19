using Microsoft.AspNetCore.DataProtection;
using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.DTOs.Podcasts;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Helpers.Auth;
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
    public class PlayerCastStreamServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private int _userId;
        private CastLinkProtector _castLinkProtector = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private Mock<IPodcastMediaClient> _podcastMediaClient = null!;
        private TestAudioFolder _audiobooks = null!;
        private PlayerCastStreamService _playerCastStreamService = null!;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _castLinkProtector = new CastLinkProtector(new EphemeralDataProtectionProvider());
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _podcastMediaClient = MockFactory.CreatePodcastMediaClient();
            _audiobooks = new TestAudioFolder();
            _playerCastStreamService = new PlayerCastStreamService(_castLinkProtector, MockFactory.CreateUserCredentialsHelper(_userId).Object, _navidromeClient.Object, new PodcastMediaService(DbContext, _podcastMediaClient.Object),
                new AudiobookMediaService(DbContext, MockFactory.CreateAudiobookPathHelper(_audiobooks.Root), new LocalFileStreamer()),
                new StationClipMediaService(DbContext, new Mock<IStationClipGenerationService>().Object, TimeProvider.System));
        }

        [TearDown]
        public void DisposeAudioFolder()
        {
            _audiobooks.Dispose();
        }

        private string Token(CastLinkKind kind, string id, StreamQuality quality = StreamQuality.High, int? userId = null, int expiresInMinutes = 60)
        {
            var link = new CastLink { UserId = userId ?? _userId, Kind = kind, Id = id, Quality = quality };
            return _castLinkProtector.Protect(link, DateTimeOffset.UtcNow.AddMinutes(expiresInMinutes));
        }

        [TestCase(StreamQuality.Medium, 192, "mp3")]
        [TestCase(StreamQuality.Original, 0, null)]
        public async Task CastStream_ShouldStreamTheLinksSongAtItsQualityAsItsUser(StreamQuality quality, int expectedBitRate, string? expectedFormat)
        {
            // Arrange
            _navidromeClient.Setup(x => x.Stream(It.Is<NavidromeCredentials>(c => c.Username == $"user{_userId}"), "s-1", expectedBitRate, expectedFormat, "bytes=100-"))
                .ReturnsAsync(() => new NavidromeBinaryResponse
                {
                    Content = new MemoryStream([1, 2, 3]),
                    ContentType = "audio/flac",
                    ContentLength = 3,
                    ContentRange = "bytes 100-102/103",
                    IsPartial = true,
                    AcceptsRanges = true
                });

            // Act
            var result = await _playerCastStreamService.CastStream(Token(CastLinkKind.Stream, "s-1", quality), "bytes=100-");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/flac"));
            Assert.That(result.Value.ContentLength, Is.EqualTo(3));
            Assert.That(result.Value.ContentRange, Is.EqualTo("bytes 100-102/103"));
            Assert.That(result.Value.IsPartial, Is.True);
            Assert.That(result.Value.AcceptsRanges, Is.True);
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task CastStream_WhenSongMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playerCastStreamService.CastStream(Token(CastLinkKind.Stream, "missing"), null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Song not found"));
        }

        [Test]
        public async Task CastStream_WhenLinkHasExpired_ShouldReturnUnauthorized()
        {
            // Act
            var result = await _playerCastStreamService.CastStream(Token(CastLinkKind.Stream, "s-1", expiresInMinutes: -1), null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("This cast link has expired"));
            _navidromeClient.Verify(x => x.Stream(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
        }

        [Test]
        public async Task CastStream_WhenTokenIsNotACastLink_ShouldReturnUnauthorized()
        {
            // Act
            var result = await _playerCastStreamService.CastStream("not-a-token", null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("This cast link has expired"));
        }

        [Test]
        public async Task CastStream_WhenGivenACoverArtLink_ShouldReturnUnauthorized()
        {
            // Act
            var result = await _playerCastStreamService.CastStream(Token(CastLinkKind.CoverArt, "s-1"), null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("This cast link has expired"));
        }

        [Test]
        public async Task CastStream_WhenUserNoLongerExists_ShouldReturnUnauthorized()
        {
            // Act
            var result = await _playerCastStreamService.CastStream(Token(CastLinkKind.Stream, "s-1", userId: 999), null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("This cast link has expired"));
        }

        [Test]
        public async Task CastCoverArt_ShouldReturnTheLargeCoverAsTheLinksUser()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetCoverArt(It.Is<NavidromeCredentials>(c => c.Username == $"user{_userId}"), "al-1", 600))
                .ReturnsAsync(() => new NavidromeBinaryResponse { Content = new MemoryStream([9]), ContentType = "image/jpeg" });

            // Act
            var result = await _playerCastStreamService.CastCoverArt(Token(CastLinkKind.CoverArt, "al-1"));

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("image/jpeg"));
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task CastCoverArt_WhenCoverMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playerCastStreamService.CastCoverArt(Token(CastLinkKind.CoverArt, "missing"));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Cover art not found"));
        }

        [Test]
        public async Task CastCoverArt_WhenGivenAStreamLink_ShouldReturnUnauthorized()
        {
            // Act
            var result = await _playerCastStreamService.CastCoverArt(Token(CastLinkKind.Stream, "s-1"));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("This cast link has expired"));
        }

        [Test]
        public async Task CastCoverArt_WhenLinkHasExpired_ShouldReturnUnauthorized()
        {
            // Act
            var result = await _playerCastStreamService.CastCoverArt(Token(CastLinkKind.CoverArt, "al-1", expiresInMinutes: -1));

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("This cast link has expired"));
        }

        [Test]
        public async Task CastStream_ForAnEpisode_ShouldStreamItFromItsHost()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            var episode = await TestDatabaseSeedHelper.SeedPodcastEpisode(DbContext, podcast.Id, "ep-1", DateTime.UtcNow);
            _podcastMediaClient.Setup(x => x.GetAudio("https://media.example.com/ep-1.mp3", null))
                .ReturnsAsync(() => new RemoteFile { Content = new MemoryStream([1, 2, 3]), ContentType = "audio/mpeg", ContentLength = 3 });

            // Act
            var result = await _playerCastStreamService.CastStream(Token(CastLinkKind.Stream, episode.Id.ToEpisodeMediaId()), null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentLength, Is.EqualTo(3));
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task CastCoverArt_ForAPodcast_ShouldSendItsLargestArtwork()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            await TestDatabaseSeedHelper.SeedPodcastImage(DbContext, podcast.Id, 160, [1]);
            await TestDatabaseSeedHelper.SeedPodcastImage(DbContext, podcast.Id, 600, [6]);

            // Act
            var result = await _playerCastStreamService.CastCoverArt(Token(CastLinkKind.CoverArt, podcast.Id.ToPodcastCoverArtId()));

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(((MemoryStream)result.Value.Content).ToArray(), Is.EqualTo(new byte[] { 6 }));
            _navidromeClient.Verify(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task CastStream_ForAnAudiobookPart_ShouldStreamItFromTheFolder()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);
            var file = book.Files.Single();
            _audiobooks.WriteFile(file.RelativePath, [1, 2, 3]);

            // Act
            var result = await _playerCastStreamService.CastStream(Token(CastLinkKind.Stream, file.Id.ToAudiobookPartMediaId()), null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentLength, Is.EqualTo(3));
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task CastCoverArt_ForAnAudiobook_ShouldSendItsLargestCover()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);
            await TestDatabaseSeedHelper.SeedAudiobookCover(DbContext, book.Id, 160, [1]);
            await TestDatabaseSeedHelper.SeedAudiobookCover(DbContext, book.Id, 600, [6]);

            // Act
            var result = await _playerCastStreamService.CastCoverArt(Token(CastLinkKind.CoverArt, book.Id.ToAudiobookCoverArtId()));

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(((MemoryStream)result.Value.Content).ToArray(), Is.EqualTo(new byte[] { 6 }));
            _navidromeClient.Verify(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }
    }
}
