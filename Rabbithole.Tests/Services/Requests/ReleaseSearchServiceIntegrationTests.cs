using Moq;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Slskd;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Slskd;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class ReleaseSearchServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const int AlbumId = 42;

        private static readonly DateTime _requestedAt = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

        private Mock<ILidarrClient> _lidarrClient = null!;
        private Mock<ISlskdClient> _slskdClient = null!;
        private ReleaseSearchService _releaseSearchService = null!;
        private int _userId;
        private int _requestId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _requestId = (await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, "album-1", AlbumId, _requestedAt)).Id;
            _lidarrClient = MockFactory.CreateLidarrClient();
            _slskdClient = MockFactory.CreateSlskdClient();
            _lidarrClient.Setup(x => x.GetAlbums(It.Is<int[]>(ids => ids.Contains(AlbumId)))).ReturnsAsync(
            [
                new LidarrAlbum { Id = AlbumId, Title = "Afterglow Avenue", Duration = 2_400_000, Statistics = new LidarrAlbumStatistics { TrackCount = 10 } }
            ]);
            _lidarrClient.Setup(x => x.GetReleases(AlbumId)).ReturnsAsync(
            [
                Release("torrent", "TorrentDownloadProtocol", "Lantern", seeders: 20),
                Release("soulseek", "SoulseekDownloadProtocol", "Slskd", seeders: null)
            ]);
            _releaseSearchService = CreateService(_lidarrClient, _slskdClient);
        }

        private ReleaseSearchService CreateService(Mock<ILidarrClient> lidarrClient, Mock<ISlskdClient> slskdClient)
        {
            return new ReleaseSearchService(
                DbContext,
                lidarrClient.Object,
                new ReleaseScoringHelper(),
                new SoulseekStatusService(slskdClient.Object),
                MockFactory.CreateCurrentUserHelper(_userId).Object);
        }

        private static LidarrRelease Release(string guid, string protocol, string indexer, int? seeders) => new()
        {
            Guid = guid,
            IndexerId = indexer == "Slskd" ? 3 : 1,
            Indexer = indexer,
            Protocol = protocol,
            Title = $"Cinder Coast - Afterglow Avenue [FLAC] [10 tracks] {guid}",
            Size = 2400L * 900 * 1000 / 8,
            AgeHours = 5.04,
            Seeders = seeders,
            Quality = new LidarrQualityModel { Quality = new LidarrQuality { Name = "FLAC" } }
        };

        [Test]
        public async Task GetReleases_ShouldRankTheReleasesAgainstTheAlbum()
        {
            // Act
            var result = await _releaseSearchService.GetReleases(_requestId);

            // Assert
            Assert.That(result.Success, Is.True);
            var dto = result.Value!;
            Assert.That(dto.ArtistName, Is.EqualTo("Cinder Coast"));
            Assert.That(dto.AlbumTitle, Is.EqualTo("Afterglow Avenue"));
            Assert.That(dto.ExpectedTrackCount, Is.EqualTo(10));
            Assert.That(dto.DurationSeconds, Is.EqualTo(2400));
            Assert.That(dto.Soulseek, Is.EqualTo(SoulseekState.Connected));
            Assert.That(dto.Releases.Select(x => x.Guid), Is.EqualTo(new[] { "soulseek", "torrent" }));

            var soulseek = dto.Releases[0];
            Assert.That(soulseek.Protocol, Is.EqualTo(ReleaseProtocol.Soulseek));
            Assert.That(soulseek.IndexerId, Is.EqualTo(3));
            Assert.That(soulseek.TrackCount, Is.EqualTo(10));
            Assert.That(soulseek.Kbps, Is.EqualTo(900));
            Assert.That(soulseek.Quality, Is.EqualTo("FLAC"));
            Assert.That(soulseek.SizeVerdict, Is.EqualTo(ReleaseSizeVerdict.Expected));
            Assert.That(soulseek.AgeHours, Is.EqualTo(5.0));
            Assert.That(soulseek.IsRecommended, Is.True);
            Assert.That(dto.Releases[1].IsRecommended, Is.False);
        }

        [Test]
        public async Task GetReleases_WhenSoulseekIsDisconnected_ShouldMarkSoulseekResultsUnavailable()
        {
            // Arrange
            _slskdClient.Setup(x => x.GetServerState()).ReturnsAsync(new SlskdServerState());

            // Act
            var result = await _releaseSearchService.GetReleases(_requestId);

            // Assert
            Assert.That(result.Value!.Soulseek, Is.EqualTo(SoulseekState.Disconnected));
            Assert.That(result.Value.Releases.Select(x => x.Guid), Is.EqualTo(new[] { "torrent", "soulseek" }));
            Assert.That(result.Value.Releases[1].IsUnavailable, Is.True);
            Assert.That(result.Value.Releases[0].IsRecommended, Is.True);
        }

        [Test]
        public async Task GetReleases_WhenSlskdIsNotSetUp_ShouldOfferSoulseekAsNormal()
        {
            // Arrange
            var service = CreateService(_lidarrClient, MockFactory.CreateSlskdClient(isConfigured: false));

            // Act
            var result = await service.GetReleases(_requestId);

            // Assert
            Assert.That(result.Value!.Soulseek, Is.EqualTo(SoulseekState.NotConfigured));
            Assert.That(result.Value.Releases.Any(x => x.IsUnavailable), Is.False);
        }

        [Test]
        public async Task GetReleases_WhenLidarrIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateLidarrClient(isConfigured: false), _slskdClient);

            // Act
            var result = await service.GetReleases(_requestId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Requests aren't set up on this server"));
        }

        [Test]
        public async Task GetReleases_ForSomeoneElsesRequest_ShouldReturnNotFound()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            var request = await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, other.Id, "album-2", 43, _requestedAt);

            // Act
            var result = await _releaseSearchService.GetReleases(request.Id);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Request not found"));
        }

        [Test]
        public async Task GetReleases_ForAnArtistRequest_ShouldFail()
        {
            // Arrange
            var request = await TestDatabaseSeedHelper.SeedArtistRequest(DbContext, _userId, "artist-1", 8, _requestedAt);

            // Act
            var result = await _releaseSearchService.GetReleases(request.Id);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Releases can only be chosen for an album request"));
        }

        [Test]
        public async Task GetReleases_WhenLidarrNoLongerHasTheAlbum_ShouldReturnNotFound()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetAlbums(It.IsAny<int[]>())).ReturnsAsync([]);

            // Act
            var result = await _releaseSearchService.GetReleases(_requestId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Lidarr no longer has this album"));
        }

        [Test]
        public async Task GetReleases_WhenTheSearchFails_ShouldThrow()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetReleases(AlbumId)).ThrowsAsync(new ExternalServiceException("Could not reach Lidarr (release search)"));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _releaseSearchService.GetReleases(_requestId));
        }

        [Test]
        public async Task GrabRelease_ShouldSendTheReleaseToLidarr()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GrabRelease("soulseek", 3)).ReturnsAsync(true);

            // Act
            var result = await _releaseSearchService.GrabRelease(new GrabReleaseRequest { RequestId = _requestId, Guid = "soulseek", IndexerId = 3 });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.GrabRelease("soulseek", 3), Times.Once);
        }

        [Test]
        public async Task GrabRelease_WhenTheSearchHasExpired_ShouldReturnNotFound()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GrabRelease("soulseek", 3)).ReturnsAsync(false);

            // Act
            var result = await _releaseSearchService.GrabRelease(new GrabReleaseRequest { RequestId = _requestId, Guid = "soulseek", IndexerId = 3 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("That search has expired. Search again and pick a release"));
        }

        [Test]
        public async Task GrabRelease_WhenLidarrIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateLidarrClient(isConfigured: false), _slskdClient);

            // Act
            var result = await service.GrabRelease(new GrabReleaseRequest { RequestId = _requestId, Guid = "soulseek", IndexerId = 3 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Requests aren't set up on this server"));
        }

        [Test]
        public async Task GrabRelease_ForAMissingRequest_ShouldReturnNotFound()
        {
            // Act
            var result = await _releaseSearchService.GrabRelease(new GrabReleaseRequest { RequestId = 999, Guid = "soulseek", IndexerId = 3 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Request not found"));
            _lidarrClient.Verify(x => x.GrabRelease(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GrabRelease_ForAnArtistRequest_ShouldFail()
        {
            // Arrange
            var request = await TestDatabaseSeedHelper.SeedArtistRequest(DbContext, _userId, "artist-1", 8, _requestedAt);

            // Act
            var result = await _releaseSearchService.GrabRelease(new GrabReleaseRequest { RequestId = request.Id, Guid = "soulseek", IndexerId = 3 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Releases can only be chosen for an album request"));
        }
    }
}
