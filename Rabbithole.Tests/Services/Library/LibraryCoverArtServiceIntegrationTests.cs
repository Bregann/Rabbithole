using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Audiobooks;
using Rabbithole.Domain.Services.Library;
using Rabbithole.Domain.Services.Podcasts;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Library
{
    [TestFixture]
    public class LibraryCoverArtServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private LibraryCoverArtService _libraryCoverArtService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _libraryCoverArtService = new LibraryCoverArtService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object, new PodcastMediaService(DbContext, MockFactory.CreatePodcastMediaClient().Object),
                new AudiobookMediaService(DbContext, MockFactory.CreateAudiobookPathHelper(null), new LocalFileStreamer()));
        }

        [TestCase(1, 64)]
        [TestCase(64, 64)]
        [TestCase(65, 160)]
        [TestCase(300, 300)]
        [TestCase(601, 600)]
        [TestCase(5000, 600)]
        public async Task GetCoverArt_ShouldSnapToAKnownSize(int requested, int expected)
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), "al-1", expected))
                .ReturnsAsync(() => new NavidromeBinaryResponse { Content = new MemoryStream([1, 2, 3]), ContentType = "image/jpeg" });

            // Act
            var result = await _libraryCoverArtService.GetCoverArt("al-1", requested);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("image/jpeg"));
            await result.Value.Content.DisposeAsync();
        }

        [Test]
        public async Task GetCoverArt_WhenCoverMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _libraryCoverArtService.GetCoverArt("missing", 300);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Cover art not found"));
        }

        [TestCase(64, 1)]
        [TestCase(160, 1)]
        [TestCase(300, 6)]
        [TestCase(2000, 6)]
        public async Task GetCoverArt_ForAPodcast_ShouldReturnTheSmallestStoredSizeThatIsBigEnough(int size, byte expected)
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);
            await TestDatabaseSeedHelper.SeedPodcastImage(DbContext, podcast.Id, 160, [1]);
            await TestDatabaseSeedHelper.SeedPodcastImage(DbContext, podcast.Id, 600, [6]);

            // Act
            var result = await _libraryCoverArtService.GetCoverArt(podcast.Id.ToPodcastCoverArtId(), size);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("image/jpeg"));
            Assert.That(((MemoryStream)result.Value.Content).ToArray(), Is.EqualTo(new[] { expected }));
            _navidromeClient.Verify(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetCoverArt_ForAPodcastWithNoArtwork_ShouldReturnNotFound()
        {
            // Arrange
            var podcast = await TestDatabaseSeedHelper.SeedPodcast(DbContext);

            // Act
            var result = await _libraryCoverArtService.GetCoverArt(podcast.Id.ToPodcastCoverArtId(), 300);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Cover art not found"));
        }

        [TestCase(64, 1)]
        [TestCase(300, 6)]
        public async Task GetCoverArt_ForAnAudiobook_ShouldReturnTheSmallestStoredSizeThatIsBigEnough(int size, byte expected)
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);
            await TestDatabaseSeedHelper.SeedAudiobookCover(DbContext, book.Id, 160, [1]);
            await TestDatabaseSeedHelper.SeedAudiobookCover(DbContext, book.Id, 600, [6]);

            // Act
            var result = await _libraryCoverArtService.GetCoverArt(book.Id.ToAudiobookCoverArtId(), size);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(((MemoryStream)result.Value.Content).ToArray(), Is.EqualTo(new[] { expected }));
            _navidromeClient.Verify(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetCoverArt_ForAnAudiobookWithNoCover_ShouldReturnNotFound()
        {
            // Arrange
            var book = await TestDatabaseSeedHelper.SeedAudiobook(DbContext);

            // Act
            var result = await _libraryCoverArtService.GetCoverArt(book.Id.ToAudiobookCoverArtId(), 300);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Cover art not found"));
        }
    }
}
