using Moq;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class RequestArtistServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        // TestDatabaseSeedHelper's requests are for this artist
        private const string ArtistId = "artist-Cinder Coast";

        private static readonly DateTime _now = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

        private Mock<ILidarrClient> _lidarrClient = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private RequestArtistService _requestArtistService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _lidarrClient = MockFactory.CreateLidarrClient();
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _requestArtistService = CreateService(_lidarrClient);
        }

        private RequestArtistService CreateService(Mock<ILidarrClient> lidarrClient)
        {
            var settings = MockFactory.CreateEnvironmentalSettingHelper(new()
            {
                { EnvironmentalSettingEnum.LidarrRootFolderPath, "/music" },
                { EnvironmentalSettingEnum.LidarrQualityProfileId, "2" },
                { EnvironmentalSettingEnum.LidarrMetadataProfileId, "3" }
            });

            return new RequestArtistService(
                DbContext,
                lidarrClient.Object,
                new LidarrAddDefaultsHelper(lidarrClient.Object, settings.Object),
                _navidromeClient.Object,
                MockFactory.CreateCurrentUserHelper(_userId).Object,
                new TestTimeProvider(new DateTimeOffset(_now)));
        }

        private static LidarrArtist Artist(bool monitored = true, string monitorNewItems = "none", DateTime? added = null) => new()
        {
            Id = 7,
            ArtistName = "Cinder Coast",
            ForeignArtistId = ArtistId,
            Overview = "Sun-bleached guitar pop.",
            ArtistType = "Group",
            Status = "continuing",
            Genres = ["Indie"],
            RemotePoster = "https://art.test/cinder.jpg",
            Images = [new LidarrImage { CoverType = "fanart", RemoteUrl = "https://art.test/cinder-wide.jpg" }],
            Monitored = monitored,
            MonitorNewItems = monitorNewItems,
            Added = added ?? _now.AddDays(-30)
        };

        private static LidarrAlbum Album(int id, string title, int files, int tracks, int year, string type = "Album", bool monitored = false) => new()
        {
            Id = id,
            ArtistId = 7,
            Title = title,
            ForeignAlbumId = $"album-{id}",
            AlbumType = type,
            ReleaseDate = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Monitored = monitored,
            RemoteCover = $"https://covers.test/{id}.jpg",
            Statistics = new LidarrAlbumStatistics { TrackFileCount = files, TrackCount = tracks, TotalTrackCount = tracks }
        };

        private void SetupArtistInLidarr(LidarrArtist artist, params LidarrAlbum[] albums)
        {
            _lidarrClient.Setup(x => x.GetArtistByForeignId(ArtistId)).ReturnsAsync(artist);
            _lidarrClient.Setup(x => x.GetArtistAlbums(artist.Id)).ReturnsAsync(albums);
        }

        [Test]
        public async Task GetArtist_WhenLidarrHasThem_ShouldReturnTheirDetailsAndAlbumsNewestFirst()
        {
            // Arrange
            SetupArtistInLidarr(Artist(monitored: true, monitorNewItems: "all"),
                Album(1, "Ember Lines", files: 5, tracks: 5, year: 2022, type: "EP"),
                Album(2, "Afterglow Avenue", files: 0, tracks: 11, year: 2024));

            // Act
            var result = await _requestArtistService.GetArtist(ArtistId);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Cinder Coast"));
            Assert.That(result.Value.Genres, Is.EqualTo(new[] { "Indie" }));
            Assert.That(result.Value.ImageUrl, Is.EqualTo("https://art.test/cinder.jpg"));
            Assert.That(result.Value.FanartUrl, Is.EqualTo("https://art.test/cinder-wide.jpg"));
            Assert.That(result.Value.Monitored, Is.True);
            Assert.That(result.Value.MonitoringNewReleases, Is.True);
            Assert.That(result.Value.Refreshing, Is.False);
            Assert.That(result.Value.Albums.Select(x => x.Title), Is.EqualTo(new[] { "Afterglow Avenue", "Ember Lines" }));
            Assert.That(result.Value.Albums[1].AlbumType, Is.EqualTo("EP"));
            Assert.That(result.Value.Albums[1].TrackFileCount, Is.EqualTo(5));
            Assert.That(result.Value.Albums[1].TrackCount, Is.EqualTo(5));
            _lidarrClient.Verify(x => x.AddArtist(It.IsAny<LidarrArtist>()), Times.Never);
        }

        [Test]
        public async Task GetArtist_ShouldWorkOutWhatIsOnDisk()
        {
            // Arrange
            SetupArtistInLidarr(Artist(),
                Album(1, "Complete", files: 10, tracks: 10, year: 2024),
                Album(2, "Partial", files: 3, tracks: 10, year: 2023),
                Album(3, "Missing", files: 0, tracks: 10, year: 2022),
                Album(4, "Downloading", files: 0, tracks: 10, year: 2021, monitored: true));
            _lidarrClient.Setup(x => x.GetQueue()).ReturnsAsync([new LidarrQueueRecord { AlbumId = 4, Size = 100, Sizeleft = 25 }]);

            // Act
            var result = await _requestArtistService.GetArtist(ArtistId);

            // Assert
            var albums = result.Value.Albums.ToDictionary(x => x.Title);
            Assert.That(albums["Complete"].State, Is.EqualTo(RequestableAlbumState.Complete));
            Assert.That(albums["Partial"].State, Is.EqualTo(RequestableAlbumState.Partial));
            Assert.That(albums["Missing"].State, Is.EqualTo(RequestableAlbumState.Missing));
            Assert.That(albums["Downloading"].State, Is.EqualTo(RequestableAlbumState.Downloading));
            Assert.That(albums["Downloading"].Progress, Is.EqualTo(0.75).Within(0.001));
            Assert.That(albums["Downloading"].Monitored, Is.True);
            Assert.That(albums["Missing"].Progress, Is.Null);
        }

        [Test]
        public async Task GetArtist_ShouldMarkTheLibrarysCopiesAndTheHouseholdsRequests()
        {
            // Arrange
            var otherUserId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext, "someone")).Id;
            var mine = await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, _userId, "album-2", 2, _now.AddDays(-1));
            await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, otherUserId, "album-3", 3, _now.AddDays(-1));
            SetupArtistInLidarr(Artist(),
                Album(1, "Ember Lines", files: 5, tracks: 5, year: 2022),
                Album(2, "Afterglow Avenue", files: 0, tracks: 11, year: 2024),
                Album(3, "Low Tide", files: 0, tracks: 8, year: 2023));
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync([new NavidromeArtist { Id = "ar-1", Name = "Cinder Coast" }]);
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "ar-1")).ReturnsAsync(new NavidromeArtist
            {
                Id = "ar-1",
                Name = "Cinder Coast",
                Album = [new NavidromeAlbum { Id = "al-1", Name = "Ember Lines" }]
            });

            // Act
            var result = await _requestArtistService.GetArtist(ArtistId);

            // Assert
            var albums = result.Value.Albums.ToDictionary(x => x.Title);
            Assert.That(result.Value.LibraryArtistId, Is.EqualTo("ar-1"));
            Assert.That(albums["Ember Lines"].LibraryAlbumId, Is.EqualTo("al-1"));
            Assert.That(albums["Afterglow Avenue"].LibraryAlbumId, Is.Null);
            Assert.That(albums["Afterglow Avenue"].RequestId, Is.EqualTo(mine.Id));
            Assert.That(albums["Afterglow Avenue"].RequestedBySomeoneElse, Is.False);
            Assert.That(albums["Low Tide"].RequestId, Is.Null);
            Assert.That(albums["Low Tide"].RequestedBySomeoneElse, Is.True);
        }

        [Test]
        public async Task GetArtist_WhenLidarrDoesNotHaveThem_ShouldAddThemUnmonitoredWithoutSearching()
        {
            // Arrange
            LidarrArtist? added = null;
            _lidarrClient.Setup(x => x.LookupArtists($"lidarr:{ArtistId}")).ReturnsAsync([new LidarrArtist { ArtistName = "Cinder Coast", ForeignArtistId = ArtistId }]);
            _lidarrClient.Setup(x => x.AddArtist(It.IsAny<LidarrArtist>()))
                .Callback((LidarrArtist artist) => added = artist)
                .ReturnsAsync((LidarrArtist artist) => new LidarrArtist { Id = 9, ArtistName = artist.ArtistName, ForeignArtistId = artist.ForeignArtistId, Added = _now });

            // Act
            var result = await _requestArtistService.GetArtist(ArtistId);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(added, Is.Not.Null);
            Assert.That(added!.Monitored, Is.False);
            Assert.That(added.MonitorNewItems, Is.EqualTo("none"));
            Assert.That(added.AddOptions!.Monitor, Is.EqualTo("none"));
            Assert.That(added.AddOptions.Monitored, Is.False);
            Assert.That(added.AddOptions.SearchForMissingAlbums, Is.False);
            Assert.That(added.RootFolderPath, Is.EqualTo("/music"));
            Assert.That(added.QualityProfileId, Is.EqualTo(2));
            Assert.That(added.MetadataProfileId, Is.EqualTo(3));
            _lidarrClient.Verify(x => x.GetArtistAlbums(9), Times.Once);
            _lidarrClient.Verify(x => x.SearchAlbums(It.IsAny<int[]>()), Times.Never);
        }

        [TestCase(true, "http://lidarr.test/artist/artist-Cinder Coast")]
        [TestCase(false, null)]
        public async Task GetArtist_ShouldLinkToLidarrForAdminsOnly(bool isAdmin, string? expected)
        {
            // Arrange
            var user = await DbContext.Users.FindAsync(_userId);
            user!.IsAdmin = isAdmin;
            await DbContext.SaveChangesAsync();
            SetupArtistInLidarr(Artist(monitored: false));
            _lidarrClient.Setup(x => x.GetArtistPageUrl(ArtistId)).Returns("http://lidarr.test/artist/artist-Cinder Coast");

            // Act
            var result = await _requestArtistService.GetArtist(ArtistId);

            // Assert
            Assert.That(result.Value.LidarrUrl, Is.EqualTo(expected));
            Assert.That(result.Value.Monitored, Is.False);
        }

        [Test]
        public async Task GetArtist_WhenJustAddedWithNoAlbumsYet_ShouldSayItIsRefreshing()
        {
            // Arrange
            SetupArtistInLidarr(Artist(added: _now.AddSeconds(-20)));

            // Act
            var result = await _requestArtistService.GetArtist(ArtistId);

            // Assert
            Assert.That(result.Value.Refreshing, Is.True);
            Assert.That(result.Value.Albums, Is.Empty);
        }

        [Test]
        public async Task GetArtist_WhenAddedLongAgoWithNoAlbums_ShouldNotBeRefreshing()
        {
            // Arrange
            SetupArtistInLidarr(Artist(added: _now.AddHours(-1)));

            // Act
            var result = await _requestArtistService.GetArtist(ArtistId);

            // Assert
            Assert.That(result.Value.Refreshing, Is.False);
        }

        [Test]
        public async Task GetArtist_WhenMusicBrainzDoesNotKnowThem_ShouldReturnNotFound()
        {
            // Act
            var result = await _requestArtistService.GetArtist(ArtistId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("MusicBrainz doesn't know this artist"));
        }

        [Test]
        public async Task GetArtist_WhenLidarrIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateLidarrClient(isConfigured: false));

            // Act
            var result = await service.GetArtist(ArtistId);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Requests aren't set up on this server"));
        }

        [Test]
        public async Task MonitorArtist_ShouldMonitorThemAndTheirNewReleases()
        {
            // Arrange
            SetupArtistInLidarr(Artist(monitored: false));

            // Act
            var result = await _requestArtistService.MonitorArtist(new MonitorArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.SetArtistMonitored(7, true, "all"), Times.Once);
            _lidarrClient.Verify(x => x.SetAlbumsMonitored(It.IsAny<int[]>(), It.IsAny<bool>()), Times.Never);
        }

        [Test]
        public async Task MonitorArtist_WhenAlreadyMonitoringNewReleases_ShouldChangeNothing()
        {
            // Arrange
            SetupArtistInLidarr(Artist(monitored: true, monitorNewItems: "all"));

            // Act
            var result = await _requestArtistService.MonitorArtist(new MonitorArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.True);
            _lidarrClient.Verify(x => x.SetArtistMonitored(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<string?>()), Times.Never);
        }

        [Test]
        public async Task MonitorArtist_WhenLidarrDoesNotHaveThem_ShouldReturnNotFound()
        {
            // Act
            var result = await _requestArtistService.MonitorArtist(new MonitorArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Lidarr doesn't have this artist"));
        }

        [Test]
        public async Task MonitorArtist_WhenLidarrIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateLidarrClient(isConfigured: false));

            // Act
            var result = await service.MonitorArtist(new MonitorArtistRequest { ForeignArtistId = ArtistId });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Requests aren't set up on this server"));
        }
    }
}
