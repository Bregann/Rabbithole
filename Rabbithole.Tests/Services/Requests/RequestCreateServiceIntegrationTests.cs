using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Lidarr;
using Rabbithole.Domain.Helpers.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class RequestCreateServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const string AlbumId = "0b3f6c1e-1d2a-4c55-9a0b-0f6e0b1c2d3e";
        private const string ArtistId = "5c1a1b8e-2f3d-4e9a-8a6b-7d0c9e1f2a3b";

        private static readonly DateTime _now = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

        private Mock<ILidarrClient> _lidarrClient = null!;
        private RequestCreateService _requestCreateService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _lidarrClient = MockFactory.CreateLidarrClient();
            _lidarrClient.Setup(x => x.AddAlbum(It.IsAny<LidarrAlbum>())).ReturnsAsync((LidarrAlbum album) => new LidarrAlbum
            {
                Id = 42,
                ArtistId = 7,
                Title = album.Title,
                ForeignAlbumId = album.ForeignAlbumId,
                RemoteCover = album.RemoteCover,
                Artist = album.Artist
            });
            _lidarrClient.Setup(x => x.AddArtist(It.IsAny<LidarrArtist>())).ReturnsAsync((LidarrArtist artist) => new LidarrArtist
            {
                Id = 8,
                ArtistName = artist.ArtistName,
                ForeignArtistId = artist.ForeignArtistId
            });
            _requestCreateService = CreateService(_lidarrClient);
        }

        private RequestCreateService CreateService(Mock<ILidarrClient> lidarrClient, string weeklyLimit = "3")
        {
            var settings = MockFactory.CreateEnvironmentalSettingHelper(new()
            {
                { EnvironmentalSettingEnum.LidarrWeeklyRequestLimit, weeklyLimit },
                { EnvironmentalSettingEnum.LidarrRootFolderPath, "/music" },
                { EnvironmentalSettingEnum.LidarrQualityProfileId, "2" },
                { EnvironmentalSettingEnum.LidarrMetadataProfileId, "3" }
            });
            var timeProvider = new TestTimeProvider(new DateTimeOffset(_now));

            return new RequestCreateService(
                DbContext,
                lidarrClient.Object,
                new LidarrAddDefaultsHelper(lidarrClient.Object, settings.Object),
                new RequestQuotaHelper(DbContext, settings.Object, timeProvider),
                MockFactory.CreateCurrentUserHelper(_userId).Object,
                timeProvider);
        }

        private void SetupAlbumLookup()
        {
            _lidarrClient.Setup(x => x.LookupAlbums($"lidarr:{AlbumId}")).ReturnsAsync(
            [
                new LidarrAlbum
                {
                    Title = "Afterglow Avenue",
                    ForeignAlbumId = AlbumId,
                    RemoteCover = "https://covers.test/afterglow.jpg",
                    Artist = new LidarrArtist { ArtistName = "Cinder Coast", ForeignArtistId = ArtistId }
                }
            ]);
        }

        private void SetupArtistLookup()
        {
            _lidarrClient.Setup(x => x.LookupArtists($"lidarr:{ArtistId}")).ReturnsAsync(
            [
                new LidarrArtist { ArtistName = "Mara Lune", ForeignArtistId = ArtistId, RemotePoster = "https://art.test/mara.jpg" }
            ]);
        }

        private async Task UseTheWholeAllowance()
        {
            for (var i = 0; i < 3; i++)
            {
                await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, $"used-{i}", 100 + i, _now.AddDays(-1 - i));
            }
        }

        [Test]
        public async Task RequestAlbum_WhenLidarrDoesNotHaveIt_ShouldAddItWithItsArtistAndSaveTheRequest()
        {
            // Arrange
            SetupAlbumLookup();

            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.AddAlbum(It.Is<LidarrAlbum>(album =>
                album.Monitored
                && album.AddOptions!.SearchForNewAlbum
                && album.Artist!.RootFolderPath == "/music"
                && album.Artist.QualityProfileId == 2
                && album.Artist.MetadataProfileId == 3
                && album.Artist.MonitorNewItems == "none"
                && album.Artist.AddOptions!.Monitor == "none"
                && !album.Artist.AddOptions.SearchForMissingAlbums)), Times.Once);

            var saved = await DbContext.MusicRequests.SingleAsync(x => x.Id == result.Value!.RequestId);
            Assert.That(saved.UserId, Is.EqualTo(_userId));
            Assert.That(saved.Kind, Is.EqualTo(RequestKind.Album));
            Assert.That(saved.ArtistName, Is.EqualTo("Cinder Coast"));
            Assert.That(saved.AlbumTitle, Is.EqualTo("Afterglow Avenue"));
            Assert.That(saved.LidarrAlbumId, Is.EqualTo(42));
            Assert.That(saved.LidarrArtistId, Is.EqualTo(7));
            Assert.That(saved.CoverUrl, Is.EqualTo("https://covers.test/afterglow.jpg"));
            Assert.That(saved.RequestedAt, Is.EqualTo(_now));
        }

        [Test]
        public async Task RequestAlbum_WhenChoosingARelease_ShouldAddItWithoutSearching()
        {
            // Arrange
            SetupAlbumLookup();

            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId, SearchAutomatically = false });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.AddAlbum(It.Is<LidarrAlbum>(album => !album.AddOptions!.SearchForNewAlbum)), Times.Once);
        }

        [Test]
        public async Task RequestAlbum_WhenLidarrKnowsItButIsNotAfterIt_ShouldMonitorAndSearch()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetAlbumByForeignId(AlbumId)).ReturnsAsync(new LidarrAlbum
            {
                Id = 50,
                ArtistId = 9,
                Title = "Afterglow Avenue",
                ForeignAlbumId = AlbumId,
                Artist = new LidarrArtist { ArtistName = "Cinder Coast", ForeignArtistId = ArtistId },
                Statistics = new LidarrAlbumStatistics { TrackCount = 10, TrackFileCount = 0 }
            });

            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.SetAlbumsMonitored(new[] { 50 }, true), Times.Once);
            _lidarrClient.Verify(x => x.SearchAlbums(new[] { 50 }), Times.Once);
            _lidarrClient.Verify(x => x.AddAlbum(It.IsAny<LidarrAlbum>()), Times.Never);
            var saved = await DbContext.MusicRequests.SingleAsync(x => x.Id == result.Value!.RequestId);
            Assert.That(saved.LidarrAlbumId, Is.EqualTo(50));
            Assert.That(saved.LidarrArtistId, Is.EqualTo(9));
        }

        [Test]
        public async Task RequestAlbum_WhenLidarrKnowsItAndChoosingARelease_ShouldOnlyMonitor()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetAlbumByForeignId(AlbumId)).ReturnsAsync(new LidarrAlbum { Id = 50, ArtistId = 9, ForeignAlbumId = AlbumId });

            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId, SearchAutomatically = false });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.SetAlbumsMonitored(new[] { 50 }, true), Times.Once);
            _lidarrClient.Verify(x => x.SearchAlbums(It.IsAny<int[]>()), Times.Never);
        }

        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public async Task RequestAlbum_WhenLidarrKnowsIt_ShouldMonitorTheArtistOnlyWhenTheyAreNot(bool artistMonitored, int monitorCalls)
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetAlbumByForeignId(AlbumId)).ReturnsAsync(new LidarrAlbum { Id = 50, ArtistId = 9, ForeignAlbumId = AlbumId });
            _lidarrClient.Setup(x => x.GetArtist(9)).ReturnsAsync(new LidarrArtist { Id = 9, Monitored = artistMonitored });

            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.SetArtistMonitored(9, true, null), Times.Exactly(monitorCalls));
        }

        [Test]
        public async Task RequestAlbum_WhenLidarrIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateLidarrClient(isConfigured: false));

            // Act
            var result = await service.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Requests aren't set up on this server"));
        }

        [Test]
        public async Task RequestAlbum_WhenSomeoneHasAlreadyRequestedIt_ShouldConflict()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, other.Id, AlbumId, 42, _now.AddDays(-20));

            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("This album has already been requested"));
        }

        [Test]
        public async Task RequestAlbum_WhenTheWeeklyLimitIsUsed_ShouldFailAndSayWhenOneFreesUp()
        {
            // Arrange
            await UseTheWholeAllowance();
            SetupAlbumLookup();

            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("You've used your 3 requests for this week. Another frees up on Fri 11 Dec at 12:00 UTC"));
            _lidarrClient.Verify(x => x.AddAlbum(It.IsAny<LidarrAlbum>()), Times.Never);
        }

        [Test]
        public async Task RequestAlbum_WithNoWeeklyLimit_ShouldAllowIt()
        {
            // Arrange
            await UseTheWholeAllowance();
            SetupAlbumLookup();
            var service = CreateService(_lidarrClient, weeklyLimit: "0");

            // Act
            var result = await service.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.True);
        }

        [Test]
        public async Task RequestAlbum_WhenLidarrAlreadyHasEveryTrack_ShouldConflict()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetAlbumByForeignId(AlbumId)).ReturnsAsync(new LidarrAlbum
            {
                Id = 50,
                ForeignAlbumId = AlbumId,
                Statistics = new LidarrAlbumStatistics { TrackCount = 10, TrackFileCount = 10 }
            });

            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("Lidarr already has this album"));
            Assert.That(await DbContext.MusicRequests.CountAsync(), Is.Zero);
        }

        [Test]
        public async Task RequestAlbum_WhenMusicBrainzDoesNotKnowIt_ShouldReturnNotFound()
        {
            // Act
            var result = await _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("MusicBrainz doesn't know this album"));
        }

        [Test]
        public async Task RequestAlbum_WhenLidarrRejectsTheAdd_ShouldThrowAndSaveNothing()
        {
            // Arrange
            SetupAlbumLookup();
            _lidarrClient.Setup(x => x.AddAlbum(It.IsAny<LidarrAlbum>())).ThrowsAsync(new ExternalServiceException("Lidarr add album returned HTTP 400"));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _requestCreateService.RequestAlbum(new RequestAlbumRequest { ForeignAlbumId = AlbumId }));
            Assert.That(await DbContext.MusicRequests.CountAsync(), Is.Zero);
        }

        [Test]
        public async Task RequestArtist_ShouldAddThemMonitoringEveryAlbumAndSaveTheRequest()
        {
            // Arrange
            SetupArtistLookup();

            // Act
            var result = await _requestCreateService.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.AddArtist(It.Is<LidarrArtist>(artist =>
                artist.RootFolderPath == "/music"
                && artist.AddOptions!.Monitor == "all"
                && artist.AddOptions.SearchForMissingAlbums
                && artist.MonitorNewItems == "none")), Times.Once);

            var saved = await DbContext.MusicRequests.SingleAsync(x => x.Id == result.Value!.RequestId);
            Assert.That(saved.Kind, Is.EqualTo(RequestKind.Artist));
            Assert.That(saved.ArtistName, Is.EqualTo("Mara Lune"));
            Assert.That(saved.LidarrArtistId, Is.EqualTo(8));
            Assert.That(saved.LidarrAlbumId, Is.Null);
            Assert.That(saved.CoverUrl, Is.EqualTo("https://art.test/mara.jpg"));
        }

        [Test]
        public async Task RequestArtist_WhenLidarrIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateLidarrClient(isConfigured: false));

            // Act
            var result = await service.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Requests aren't set up on this server"));
        }

        [Test]
        public async Task RequestArtist_WhenAlreadyRequested_ShouldConflict()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedArtistRequest(DbContext, _userId, ArtistId, 8, _now.AddDays(-30));

            // Act
            var result = await _requestCreateService.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("This artist has already been requested"));
        }

        [Test]
        public async Task RequestArtist_WhenTheWeeklyLimitIsUsed_ShouldFail()
        {
            // Arrange
            await UseTheWholeAllowance();

            // Act
            var result = await _requestCreateService.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Does.StartWith("You've used your 3 requests for this week."));
        }

        [Test]
        public async Task RequestArtist_WhenLidarrHasSomeOfTheirAlbums_ShouldSearchOnlyForTheMonitoredMissingOnes()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetArtistByForeignId(ArtistId)).ReturnsAsync(new LidarrArtist { Id = 8, ArtistName = "Mara Lune", ForeignArtistId = ArtistId, RemotePoster = "https://art.test/mara.jpg" });
            _lidarrClient.Setup(x => x.GetArtistAlbums(8)).ReturnsAsync(
            [
                new LidarrAlbum { Id = 1, Title = "Had", Statistics = new LidarrAlbumStatistics { TrackCount = 10, TrackFileCount = 10 } },
                new LidarrAlbum { Id = 2, Title = "Missing", Monitored = true, Statistics = new LidarrAlbumStatistics { TrackCount = 9, TrackFileCount = 0 } },
                new LidarrAlbum { Id = 3, Title = "Half", Monitored = true, Statistics = new LidarrAlbumStatistics { TrackCount = 8, TrackFileCount = 4 } },
                new LidarrAlbum { Id = 4, Title = "Duplicate single", Monitored = false, Statistics = new LidarrAlbumStatistics { TrackCount = 1, TrackFileCount = 0 } }
            ]);

            // Act
            var result = await _requestCreateService.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.SetAlbumsMonitored(It.IsAny<int[]>(), It.IsAny<bool>()), Times.Never);
            _lidarrClient.Verify(x => x.SearchAlbums(It.Is<int[]>(ids => ids.SequenceEqual(new[] { 2, 3 }))), Times.Once);
            _lidarrClient.Verify(x => x.AddArtist(It.IsAny<LidarrArtist>()), Times.Never);

            var saved = await DbContext.MusicRequests.SingleAsync(x => x.Id == result.Value.RequestId);
            Assert.That(saved.Kind, Is.EqualTo(RequestKind.Artist));
            Assert.That(saved.LidarrArtistId, Is.EqualTo(8));
            Assert.That(saved.CoverUrl, Is.EqualTo("https://art.test/mara.jpg"));
        }

        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public async Task RequestArtist_WhenLidarrHasThem_ShouldMonitorTheArtistOnlyWhenTheyAreNot(bool artistMonitored, int monitorCalls)
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetArtistByForeignId(ArtistId)).ReturnsAsync(new LidarrArtist { Id = 8, ArtistName = "Mara Lune", ForeignArtistId = ArtistId, Monitored = artistMonitored });
            _lidarrClient.Setup(x => x.GetArtistAlbums(8)).ReturnsAsync([new LidarrAlbum { Id = 2, Monitored = true, Statistics = new LidarrAlbumStatistics { TrackCount = 9 } }]);

            // Act
            var result = await _requestCreateService.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.SetArtistMonitored(8, true, null), Times.Exactly(monitorCalls));
        }

        [Test]
        public async Task RequestArtist_WhenLidarrHasEverythingByThem_ShouldConflict()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetArtistByForeignId(ArtistId)).ReturnsAsync(new LidarrArtist { Id = 8, ArtistName = "Mara Lune", ForeignArtistId = ArtistId });
            _lidarrClient.Setup(x => x.GetArtistAlbums(8)).ReturnsAsync(
            [
                new LidarrAlbum { Id = 1, Title = "Had", Statistics = new LidarrAlbumStatistics { TrackCount = 10, TrackFileCount = 10 } }
            ]);

            // Act
            var result = await _requestCreateService.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("Lidarr already has everything by Mara Lune"));
            Assert.That(await DbContext.MusicRequests.CountAsync(), Is.Zero);
        }

        [Test]
        public async Task RequestArtist_WhenEverythingMissingIsUnmonitored_ShouldConflictAndLeaveItAlone()
        {
            // Arrange
            _lidarrClient.Setup(x => x.GetArtistByForeignId(ArtistId)).ReturnsAsync(new LidarrArtist { Id = 8, ArtistName = "Mara Lune", ForeignArtistId = ArtistId });
            _lidarrClient.Setup(x => x.GetArtistAlbums(8)).ReturnsAsync(
            [
                new LidarrAlbum { Id = 1, Title = "Had", Monitored = true, Statistics = new LidarrAlbumStatistics { TrackCount = 10, TrackFileCount = 10 } },
                new LidarrAlbum { Id = 2, Title = "Duplicate single", Monitored = false, Statistics = new LidarrAlbumStatistics { TrackCount = 1, TrackFileCount = 0 } }
            ]);

            // Act
            var result = await _requestCreateService.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("Everything missing by Mara Lune is unmonitored. Request the albums you want one by one"));
            _lidarrClient.Verify(x => x.SetAlbumsMonitored(It.IsAny<int[]>(), It.IsAny<bool>()), Times.Never);
            _lidarrClient.Verify(x => x.SearchAlbums(It.IsAny<int[]>()), Times.Never);
            Assert.That(await DbContext.MusicRequests.CountAsync(), Is.Zero);
        }

        [Test]
        public async Task RequestArtist_WhenMusicBrainzDoesNotKnowThem_ShouldReturnNotFound()
        {
            // Act
            var result = await _requestCreateService.RequestArtist(new RequestArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("MusicBrainz doesn't know this artist"));
        }
    }
}
