using Microsoft.Extensions.Caching.Memory;
using Moq;
using Rabbithole.Domain.DTOs.Deezer;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Discover
{
    [TestFixture]
    public class ArtistPreviewServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<IDeezerClient> _deezerClient = null!;
        private MemoryCache _memoryCache = null!;
        private ArtistPreviewService _artistPreviewService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _deezerClient = MockFactory.CreateDeezerClient();
            _memoryCache = new MemoryCache(new MemoryCacheOptions());
            _artistPreviewService = new ArtistPreviewService(_deezerClient.Object, _memoryCache);
        }

        [TearDown]
        public void DisposeCache()
        {
            _memoryCache.Dispose();
        }

        [Test]
        public async Task GetTopTracks_ShouldMapTheTracksAndSayWhichHavePreviews()
        {
            // Arrange
            _deezerClient.Setup(x => x.GetTopTracks(4101, 8)).ReturnsAsync(
            [
                new DeezerTrack { Id = 1, Title = "Afterglow", Duration = 214, Preview = "https://cdn.test/1.mp3", Album = new DeezerTrackAlbum { Title = "Afterglow Avenue", CoverMedium = "https://img.test/c.jpg" } },
                new DeezerTrack { Id = 2, Title = "No Preview", Duration = 180, Preview = "" }
            ]);

            // Act
            var result = await _artistPreviewService.GetTopTracks(4101);

            // Assert
            Assert.That(result.Success, Is.True);
            var tracks = result.Value!.Tracks;
            Assert.That(tracks.Select(x => x.DeezerId), Is.EqualTo(new long[] { 1, 2 }));
            Assert.That(tracks[0].AlbumTitle, Is.EqualTo("Afterglow Avenue"));
            Assert.That(tracks[0].CoverUrl, Is.EqualTo("https://img.test/c.jpg"));
            Assert.That(tracks[0].DurationSeconds, Is.EqualTo(214));
            Assert.That(tracks.Select(x => x.HasPreview), Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public async Task GetTopTracks_ShouldCacheThem()
        {
            // Arrange
            _deezerClient.Setup(x => x.GetTopTracks(4101, 8)).ReturnsAsync([new DeezerTrack { Id = 1, Title = "Afterglow" }]);

            // Act
            await _artistPreviewService.GetTopTracks(4101);
            await _artistPreviewService.GetTopTracks(4101);

            // Assert
            _deezerClient.Verify(x => x.GetTopTracks(4101, 8), Times.Once);
        }

        [Test]
        public async Task GetTopTracks_WhenDeezerHasNoSuchArtist_ShouldReturnNotFound()
        {
            // Arrange
            _deezerClient.Setup(x => x.GetTopTracks(1, 8)).ReturnsAsync((DeezerTrack[]?)null);

            // Act
            var result = await _artistPreviewService.GetTopTracks(1);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Artist not found"));
        }

        [Test]
        public async Task GetTopTracks_WhenDeezerIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = new ArtistPreviewService(MockFactory.CreateDeezerClient(isConfigured: false).Object, _memoryCache);

            // Act
            var result = await service.GetTopTracks(4101);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("The artist graph isn't set up on this server"));
        }

        [Test]
        public async Task GetPreview_ShouldReturnTheAudio()
        {
            // Arrange
            var audio = new MemoryStream([1, 2, 3]);
            _deezerClient.Setup(x => x.GetPreview(9001)).ReturnsAsync(new DeezerPreview { Content = audio, ContentType = "audio/mpeg", ContentLength = 3 });

            // Act
            var result = await _artistPreviewService.GetPreview(9001);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.Content, Is.SameAs(audio));
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentLength, Is.EqualTo(3));
            await audio.DisposeAsync();
        }

        [Test]
        public async Task GetPreview_WhenThereIsNoPreview_ShouldReturnNotFound()
        {
            // Act
            var result = await _artistPreviewService.GetPreview(9001);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Deezer has no preview for this track"));
        }

        [Test]
        public async Task GetPreview_WhenDeezerIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = new ArtistPreviewService(MockFactory.CreateDeezerClient(isConfigured: false).Object, _memoryCache);

            // Act
            var result = await service.GetPreview(9001);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("The artist graph isn't set up on this server"));
        }

        [Test]
        public async Task GetPreview_WhenDeezerIsUnreachable_ShouldThrow()
        {
            // Arrange
            _deezerClient.Setup(x => x.GetPreview(9001)).ThrowsAsync(new ExternalServiceException("Could not reach Deezer (track)"));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _artistPreviewService.GetPreview(9001));
        }
    }
}
