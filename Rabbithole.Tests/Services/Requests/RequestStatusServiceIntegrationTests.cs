using Moq;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class RequestStatusServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const int ArtistId = 7;
        private const int AlbumId = 42;

        private static readonly DateTime _requestedAt = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

        private Mock<ILidarrClient> _lidarrClient = null!;
        private RequestStatusService _requestStatusService = null!;
        private MusicRequest _albumRequest = null!;
        private MusicRequest _artistRequest = null!;

        protected override async Task CustomSetUp()
        {
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _albumRequest = await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, user.Id, "album-1", AlbumId, _requestedAt, lidarrArtistId: ArtistId);
            _artistRequest = await TestDatabaseSeedHelper.SeedArtistRequest(DbContext, user.Id, "artist-1", 8, _requestedAt);
            _lidarrClient = MockFactory.CreateLidarrClient();
            _requestStatusService = new RequestStatusService(_lidarrClient.Object);
        }

        private void SetupAlbum(int trackCount = 10, int trackFileCount = 0)
        {
            _lidarrClient.Setup(x => x.GetAlbums(It.Is<int[]>(ids => ids.Contains(AlbumId)))).ReturnsAsync(
            [
                new LidarrAlbum { Id = AlbumId, ArtistId = ArtistId, Statistics = new LidarrAlbumStatistics { TrackCount = trackCount, TrackFileCount = trackFileCount } }
            ]);
        }

        private void SetupHistory(string eventType, Dictionary<string, string?>? data = null)
        {
            _lidarrClient.Setup(x => x.GetAlbumHistory(ArtistId, AlbumId)).ReturnsAsync(
            [
                new LidarrHistoryRecord { AlbumId = AlbumId, ArtistId = ArtistId, EventType = eventType, SourceTitle = "Cinder Coast - Afterglow Avenue [FLAC]", Data = data ?? [] }
            ]);
        }

        [Test]
        public async Task GetProgress_WithNoRequests_ShouldReturnNothingWithoutAskingLidarr()
        {
            // Act
            var result = await _requestStatusService.GetProgress([]);

            // Assert
            Assert.That(result, Is.Empty);
            _lidarrClient.Verify(x => x.GetQueue(), Times.Never);
        }

        [Test]
        public async Task GetProgress_WhenTheAlbumHasEveryTrack_ShouldBeImported()
        {
            // Arrange
            SetupAlbum(trackFileCount: 10);

            // Act
            var result = await _requestStatusService.GetProgress([_albumRequest]);

            // Assert
            Assert.That(result[_albumRequest.Id].Status, Is.EqualTo(RequestStatus.Imported));
        }

        [Test]
        public async Task GetProgress_WhenLidarrNoLongerHasTheAlbum_ShouldBeFailed()
        {
            // Act
            var result = await _requestStatusService.GetProgress([_albumRequest]);

            // Assert
            Assert.That(result[_albumRequest.Id].Status, Is.EqualTo(RequestStatus.Failed));
            Assert.That(result[_albumRequest.Id].Message, Is.EqualTo("Removed from Lidarr"));
        }

        [Test]
        public async Task GetProgress_WhileInTheQueue_ShouldBeDownloadingWithProgress()
        {
            // Arrange
            SetupAlbum();
            _lidarrClient.Setup(x => x.GetQueue()).ReturnsAsync(
            [
                new LidarrQueueRecord { AlbumId = AlbumId, ArtistId = ArtistId, Size = 1000, Sizeleft = 250, TrackedDownloadStatus = "ok", TrackedDownloadState = "downloading" },
                new LidarrQueueRecord { AlbumId = 99, Size = 1000, Sizeleft = 1000 }
            ]);

            // Act
            var result = await _requestStatusService.GetProgress([_albumRequest]);

            // Assert
            Assert.That(result[_albumRequest.Id].Status, Is.EqualTo(RequestStatus.Downloading));
            Assert.That(result[_albumRequest.Id].Progress, Is.EqualTo(0.75).Within(0.0001));
        }

        [Test]
        public async Task GetProgress_WhenTheQueuedDownloadFailed_ShouldBeFailedWithLidarrsMessage()
        {
            // Arrange
            SetupAlbum();
            _lidarrClient.Setup(x => x.GetQueue()).ReturnsAsync(
            [
                new LidarrQueueRecord
                {
                    AlbumId = AlbumId,
                    Size = 1000,
                    Sizeleft = 0,
                    TrackedDownloadStatus = "warning",
                    TrackedDownloadState = "importBlocked",
                    StatusMessages = [new LidarrQueueStatusMessage { Title = "Afterglow", Messages = ["Album match is not close enough"] }]
                }
            ]);

            // Act
            var result = await _requestStatusService.GetProgress([_albumRequest]);

            // Assert
            Assert.That(result[_albumRequest.Id].Status, Is.EqualTo(RequestStatus.Failed));
            Assert.That(result[_albumRequest.Id].Message, Is.EqualTo("Album match is not close enough"));
        }

        [Test]
        public async Task GetProgress_WhenGrabbedButNotQueued_ShouldBeDownloading()
        {
            // Arrange
            SetupAlbum();
            SetupHistory("grabbed");

            // Act
            var result = await _requestStatusService.GetProgress([_albumRequest]);

            // Assert
            Assert.That(result[_albumRequest.Id].Status, Is.EqualTo(RequestStatus.Downloading));
            Assert.That(result[_albumRequest.Id].Message, Is.EqualTo("Cinder Coast - Afterglow Avenue [FLAC]"));
        }

        [Test]
        public async Task GetProgress_WhenTheLastDownloadFailed_ShouldBeFailedWithItsMessage()
        {
            // Arrange
            SetupAlbum();
            SetupHistory("downloadFailed", new() { { "message", "Stalled with no peers" } });

            // Act
            var result = await _requestStatusService.GetProgress([_albumRequest]);

            // Assert
            Assert.That(result[_albumRequest.Id].Status, Is.EqualTo(RequestStatus.Failed));
            Assert.That(result[_albumRequest.Id].Message, Is.EqualTo("Stalled with no peers"));
        }

        [Test]
        public async Task GetProgress_WhenTheLastEventWasAnImport_ShouldBeImported()
        {
            // Arrange
            SetupAlbum(trackFileCount: 4);
            SetupHistory("downloadImported");

            // Act
            var result = await _requestStatusService.GetProgress([_albumRequest]);

            // Assert
            Assert.That(result[_albumRequest.Id].Status, Is.EqualTo(RequestStatus.Imported));
        }

        [Test]
        public async Task GetProgress_WhenNothingHasHappenedYet_ShouldBeRequested()
        {
            // Arrange
            SetupAlbum();

            // Act
            var result = await _requestStatusService.GetProgress([_albumRequest]);

            // Assert
            Assert.That(result[_albumRequest.Id].Status, Is.EqualTo(RequestStatus.Requested));
        }

        [Test]
        public async Task GetProgress_ForAnArtistWithEveryTrack_ShouldBeImported()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetArtist(8)).ReturnsAsync(new LidarrArtist { Id = 8, Statistics = new LidarrArtistStatistics { TrackFileCount = 12, TrackCount = 12 } });

            // Act
            var result = await _requestStatusService.GetProgress([_artistRequest]);

            // Assert
            Assert.That(result[_artistRequest.Id].Status, Is.EqualTo(RequestStatus.Imported));
        }

        [Test]
        public async Task GetProgress_ForAnArtistWithSomeTracks_ShouldBeRequestedWithHowManyAreIn()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetArtist(8)).ReturnsAsync(new LidarrArtist { Id = 8, Statistics = new LidarrArtistStatistics { TrackFileCount = 12, TrackCount = 40 } });

            // Act
            var result = await _requestStatusService.GetProgress([_artistRequest]);

            // Assert
            Assert.That(result[_artistRequest.Id].Status, Is.EqualTo(RequestStatus.Requested));
            Assert.That(result[_artistRequest.Id].Message, Is.EqualTo("12 of 40 tracks in so far"));
        }

        [Test]
        public async Task GetProgress_ForAnArtistWithoutFiles_ShouldBeRequested()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetArtist(8)).ReturnsAsync(new LidarrArtist { Id = 8 });

            // Act
            var result = await _requestStatusService.GetProgress([_artistRequest]);

            // Assert
            Assert.That(result[_artistRequest.Id].Status, Is.EqualTo(RequestStatus.Requested));
        }

        [Test]
        public async Task GetProgress_ForAnArtistBeingDownloaded_ShouldBeDownloading()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetQueue()).ReturnsAsync([new LidarrQueueRecord { ArtistId = 8, AlbumId = 300, Size = 100, Sizeleft = 90 }]);

            // Act
            var result = await _requestStatusService.GetProgress([_artistRequest]);

            // Assert
            Assert.That(result[_artistRequest.Id].Status, Is.EqualTo(RequestStatus.Downloading));
            Assert.That(result[_artistRequest.Id].Progress, Is.EqualTo(0.1).Within(0.0001));
        }

        [Test]
        public async Task GetProgress_ForAnArtistLidarrNoLongerHas_ShouldBeFailed()
        {
            // Act
            var result = await _requestStatusService.GetProgress([_artistRequest]);

            // Assert
            Assert.That(result[_artistRequest.Id].Status, Is.EqualTo(RequestStatus.Failed));
            Assert.That(result[_artistRequest.Id].Message, Is.EqualTo("Removed from Lidarr"));
        }

        [Test]
        public async Task GetProgress_WhenLidarrIsUnreachable_ShouldThrow()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetQueue()).ThrowsAsync(new ExternalServiceException("Could not reach Lidarr (queue)"));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _requestStatusService.GetProgress([_albumRequest, _artistRequest]));
        }
    }
}
