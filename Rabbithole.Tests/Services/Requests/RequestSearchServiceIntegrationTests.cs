using Moq;
using Rabbithole.Domain.DTOs.Deezer;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Requests;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Requests
{
    [TestFixture]
    public class RequestSearchServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _requestedAt = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

        private Mock<ILidarrClient> _lidarrClient = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private Mock<IDeezerClient> _deezerClient = null!;
        private RequestSearchService _requestSearchService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _lidarrClient = MockFactory.CreateLidarrClient();
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
                .ReturnsAsync(new NavidromeSearchResult());
            _deezerClient = MockFactory.CreateDeezerClient();
            _requestSearchService = CreateService(_lidarrClient);
        }

        private RequestSearchService CreateService(Mock<ILidarrClient> lidarrClient)
        {
            return new RequestSearchService(DbContext, lidarrClient.Object, _navidromeClient.Object, _deezerClient.Object, MockFactory.CreateCurrentUserHelper(_userId).Object);
        }

        private static LidarrArtist Artist(string id, string name) => new() { ForeignArtistId = id, ArtistName = name, RemotePoster = $"https://art.test/{id}.jpg" };

        private static LidarrAlbum Album(string id, string title, string artist) => new()
        {
            ForeignAlbumId = id,
            Title = title,
            AlbumType = "Album",
            ReleaseDate = new DateTime(2021, 5, 1, 0, 0, 0, DateTimeKind.Utc),
            RemoteCover = $"https://covers.test/{id}.jpg",
            Artist = new LidarrArtist { ArtistName = artist, ForeignArtistId = $"{artist}-id" }
        };

        [Test]
        public async Task Search_WhenLidarrIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateLidarrClient(isConfigured: false));

            // Act
            var result = await service.Search("cinder");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Requests aren't set up on this server"));
        }

        [Test]
        public async Task Search_WithAOneLetterQuery_ShouldReturnNothingWithoutAskingLidarr()
        {
            // Act
            var result = await _requestSearchService.Search(" c ");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.Artists, Is.Empty);
            Assert.That(result.Value.Albums, Is.Empty);
            _lidarrClient.Verify(x => x.LookupArtists(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task Search_ShouldMapLidarrsArtistsAndAlbums()
        {
            // Arrange
            _lidarrClient.Setup(x => x.LookupArtists("cinder")).ReturnsAsync([Artist("a1", "Cinder Coast"), Artist("", "No MusicBrainz id")]);
            _lidarrClient.Setup(x => x.LookupAlbums("cinder")).ReturnsAsync([Album("b1", "Afterglow Avenue", "Cinder Coast")]);

            // Act
            var result = await _requestSearchService.Search("cinder");

            // Assert
            Assert.That(result.Success, Is.True);
            var artist = result.Value!.Artists.Single();
            Assert.That(artist.ForeignArtistId, Is.EqualTo("a1"));
            Assert.That(artist.ImageUrl, Is.EqualTo("https://art.test/a1.jpg"));
            Assert.That(artist.LibraryArtist, Is.Null);
            Assert.That(artist.RequestId, Is.Null);
            var album = result.Value.Albums.Single();
            Assert.That(album.Title, Is.EqualTo("Afterglow Avenue"));
            Assert.That(album.ArtistName, Is.EqualTo("Cinder Coast"));
            Assert.That(album.Year, Is.EqualTo(2021));
            Assert.That(album.CoverUrl, Is.EqualTo("https://covers.test/b1.jpg"));
            Assert.That(album.LibraryAlbumId, Is.Null);
        }

        [Test]
        public async Task Search_ShouldMarkWhatIsAlreadyInTheLibrary()
        {
            // Arrange
            _lidarrClient.Setup(x => x.LookupArtists("ada")).ReturnsAsync([Artist("a1", "Ada Wren")]);
            _lidarrClient.Setup(x => x.LookupAlbums("ada")).ReturnsAsync([Album("b1", "Glass Harbour", "Ada Wren"), Album("b2", "Tideline", "Ada Wren")]);
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync([new NavidromeArtist { Id = "ar-1", Name = "ADA WREN", AlbumCount = 2 }]);
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), "ada", 0, It.IsAny<int>(), 0))
                .ReturnsAsync(new NavidromeSearchResult { Album = [new NavidromeAlbum { Id = "al-7", Name = "Glass Harbour", Artist = "Ada Wren" }] });

            // Act
            var result = await _requestSearchService.Search("ada");

            // Assert
            Assert.That(result.Value!.Artists.Single().LibraryArtist!.Id, Is.EqualTo("ar-1"));
            Assert.That(result.Value.Albums.Select(x => x.LibraryAlbumId), Is.EqualTo(new[] { "al-7", null }));
        }

        [Test]
        public async Task Search_ShouldMarkWhatHasAlreadyBeenRequestedByAnyone()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            var albumRequest = await TestDatabaseSeedHelper.SeedAlbumRequest(DbContext, other.Id, "b1", 42, _requestedAt);
            var artistRequest = await TestDatabaseSeedHelper.SeedArtistRequest(DbContext, _userId, "a1", 8, _requestedAt);
            _lidarrClient.Setup(x => x.LookupArtists("cinder")).ReturnsAsync([Artist("a1", "Cinder Coast")]);
            _lidarrClient.Setup(x => x.LookupAlbums("cinder")).ReturnsAsync([Album("b1", "Afterglow Avenue", "Cinder Coast"), Album("b2", "Low Tide", "Cinder Coast")]);

            // Act
            var result = await _requestSearchService.Search("cinder");

            // Assert
            Assert.That(result.Value!.Artists.Single().RequestId, Is.EqualTo(artistRequest.Id));
            Assert.That(result.Value.Albums.Select(x => x.RequestId), Is.EqualTo(new int?[] { albumRequest.Id, null }));
        }

        [Test]
        public async Task Search_ShouldLimitTheResults()
        {
            // Arrange
            _lidarrClient.Setup(x => x.LookupArtists("the")).ReturnsAsync([.. Enumerable.Range(1, 10).Select(x => Artist($"a{x}", $"Artist {x}"))]);
            _lidarrClient.Setup(x => x.LookupAlbums("the")).ReturnsAsync([.. Enumerable.Range(1, 20).Select(x => Album($"b{x}", $"Album {x}", "Artist"))]);

            // Act
            var result = await _requestSearchService.Search("the");

            // Assert
            Assert.That(result.Value!.Artists, Has.Length.EqualTo(6));
            Assert.That(result.Value.Albums, Has.Length.EqualTo(12));
        }

        [Test]
        public async Task Search_WhenLidarrIsUnreachable_ShouldThrow()
        {
            // Arrange
            _lidarrClient.Setup(x => x.LookupAlbums(It.IsAny<string>())).ThrowsAsync(new ExternalServiceException("Could not reach Lidarr (album lookup)"));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _requestSearchService.Search("cinder"));
        }
        [Test]
        public async Task SearchSongAlbum_WhenTheAlbumIsKnown_ShouldSearchForItAndPutItFirst()
        {
            // Arrange
            _lidarrClient.Setup(x => x.LookupAlbums("Cinder Coast Afterglow Avenue")).ReturnsAsync(
            [
                Album("other", "Afterglow Avenue Live", "Cinder Coast"),
                Album("wanted", "Afterglow Avenue (Deluxe Edition)", "Cinder Coast")
            ]);

            // Act
            var result = await _requestSearchService.SearchSongAlbum("Cinder Coast", "Night Bus", "Afterglow Avenue");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.AlbumTitle, Is.EqualTo("Afterglow Avenue"));
            Assert.That(result.Value.Query, Is.EqualTo("Cinder Coast Afterglow Avenue"));
            Assert.That(result.Value.Results.Albums.Select(x => x.ForeignAlbumId), Is.EqualTo(new[] { "wanted", "other" }));
            _deezerClient.Verify(x => x.SearchTracks(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task SearchSongAlbum_WhenTheAlbumIsUnknown_ShouldFindItOnDeezer()
        {
            // Arrange
            _deezerClient.Setup(x => x.SearchTracks("Cinder Coast", "Night Bus", 5)).ReturnsAsync(
            [
                new DeezerTrack { Title = "Night Bus (Remix)", Artist = new DeezerTrackArtist { Name = "Cinder Coast" }, Album = new DeezerTrackAlbum { Title = "Remixes" } },
                new DeezerTrack { Title = "Night Bus", Artist = new DeezerTrackArtist { Name = "Cinder Coast" }, Album = new DeezerTrackAlbum { Title = "Afterglow Avenue" } }
            ]);
            _lidarrClient.Setup(x => x.LookupAlbums("Cinder Coast Afterglow Avenue")).ReturnsAsync([Album("wanted", "Afterglow Avenue", "Cinder Coast")]);

            // Act
            var result = await _requestSearchService.SearchSongAlbum("Cinder Coast", "Night Bus", null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.AlbumTitle, Is.EqualTo("Afterglow Avenue"));
            Assert.That(result.Value.Results.Albums.Single().ForeignAlbumId, Is.EqualTo("wanted"));
        }

        [Test]
        public async Task SearchSongAlbum_WhenDeezerCannotBeReached_ShouldSearchForTheArtist()
        {
            // Arrange
            _deezerClient.Setup(x => x.SearchTracks(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>())).ThrowsAsync(new ExternalServiceException("Deezer is down"));
            _lidarrClient.Setup(x => x.LookupArtists("Cinder Coast")).ReturnsAsync([Artist("cinder", "Cinder Coast")]);

            // Act
            var result = await _requestSearchService.SearchSongAlbum("Cinder Coast", "Night Bus", " ");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.AlbumTitle, Is.Null);
            Assert.That(result.Value.Query, Is.EqualTo("Cinder Coast"));
            Assert.That(result.Value.Results.Artists.Single().Name, Is.EqualTo("Cinder Coast"));
        }

        [Test]
        public async Task SearchSongAlbum_WhenLidarrIsNotSetUp_ShouldFail()
        {
            // Arrange
            var service = CreateService(MockFactory.CreateLidarrClient(isConfigured: false));

            // Act
            var result = await service.SearchSongAlbum("Cinder Coast", "Night Bus", "Afterglow Avenue");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Requests aren't set up on this server"));
        }
    }
}
