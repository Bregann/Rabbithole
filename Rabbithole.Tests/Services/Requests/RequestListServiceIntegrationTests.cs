using Moq;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class RequestListServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

        private Mock<ILidarrClient> _lidarrClient = null!;
        private RequestListService _requestListService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _lidarrClient = MockFactory.CreateLidarrClient();
            _requestListService = CreateService(_lidarrClient);
        }

        private RequestListService CreateService(Mock<ILidarrClient> lidarrClient)
        {
            var settings = MockFactory.CreateEnvironmentalSettingHelper(new() { { EnvironmentalSettingEnum.LidarrWeeklyRequestLimit, "2" } });

            return new RequestListService(
                DbContext,
                lidarrClient.Object,
                new RequestStatusService(lidarrClient.Object),
                new RequestQuotaHelper(DbContext, settings.Object, new TestTimeProvider(new DateTimeOffset(_now))),
                MockFactory.CreateCurrentUserHelper(_userId).Object);
        }

        [Test]
        public async Task GetRequests_ShouldListTheUsersRequestsNewestFirstWithTheirStatus()
        {
            // Arrange
            var older = await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, "album-1", 42, _now.AddDays(-10));
            var newer = await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, "album-2", 43, _now.AddDays(-1), albumTitle: "Low Tide");
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, other.Id, "album-3", 44, _now.AddDays(-2));
            _lidarrClient.Setup(x => x.GetAlbums(It.IsAny<int[]>())).ReturnsAsync(
            [
                new LidarrAlbum { Id = 42, ArtistId = 7, Statistics = new LidarrAlbumStatistics { TrackCount = 10, TrackFileCount = 10 } },
                new LidarrAlbum { Id = 43, ArtistId = 7, Statistics = new LidarrAlbumStatistics { TrackCount = 10 } }
            ]);
            _lidarrClient.Setup(x => x.GetQueue()).ReturnsAsync([new LidarrQueueRecord { AlbumId = 43, Size = 100, Sizeleft = 50 }]);

            // Act
            var result = await _requestListService.GetRequests();

            // Assert
            Assert.That(result.Enabled, Is.True);
            Assert.That(result.WeeklyLimit, Is.EqualTo(2));
            Assert.That(result.UsedThisWeek, Is.EqualTo(1));
            Assert.That(result.NextFreeAt, Is.Null);
            Assert.That(result.Requests.Select(x => x.Id), Is.EqualTo(new[] { newer.Id, older.Id }));
            Assert.That(result.Requests[0].AlbumTitle, Is.EqualTo("Low Tide"));
            Assert.That(result.Requests[0].Status, Is.EqualTo(RequestStatus.Downloading));
            Assert.That(result.Requests[0].Progress, Is.EqualTo(0.5).Within(0.0001));
            Assert.That(result.Requests[1].Status, Is.EqualTo(RequestStatus.Imported));
        }

        [Test]
        public async Task GetRequests_WhenTheWeeklyLimitIsUsed_ShouldSayWhenOneFreesUp()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, "album-1", 42, _now.AddDays(-3));
            await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, "album-2", 43, _now.AddDays(-1));

            // Act
            var result = await _requestListService.GetRequests();

            // Assert
            Assert.That(result.UsedThisWeek, Is.EqualTo(2));
            Assert.That(result.NextFreeAt, Is.EqualTo(_now.AddDays(4)));
        }

        [Test]
        public async Task GetRequests_WithNoRequests_ShouldBeEmpty()
        {
            // Act
            var result = await _requestListService.GetRequests();

            // Assert
            Assert.That(result.Enabled, Is.True);
            Assert.That(result.Requests, Is.Empty);
        }

        [Test]
        public async Task GetRequests_WhenLidarrIsNotSetUp_ShouldBeDisabledWithoutAskingLidarr()
        {
            // Arrange
            var lidarrClient = MockFactory.CreateLidarrClient(isConfigured: false);
            await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, "album-1", 42, _now.AddDays(-1));
            var service = CreateService(lidarrClient);

            // Act
            var result = await service.GetRequests();

            // Assert
            Assert.That(result.Enabled, Is.False);
            Assert.That(result.Requests, Is.Empty);
            lidarrClient.Verify(x => x.GetQueue(), Times.Never);
        }

        [Test]
        public async Task GetRequests_WhenLidarrIsUnreachable_ShouldThrow()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, "album-1", 42, _now.AddDays(-1));
            _lidarrClient.Setup(x => x.GetQueue()).ThrowsAsync(new ExternalServiceException("Could not reach Lidarr (queue)"));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(_requestListService.GetRequests);
        }
    }
}
