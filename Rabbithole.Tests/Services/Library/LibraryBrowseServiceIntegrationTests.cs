using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Library;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Library
{
    [TestFixture]
    public class LibraryBrowseServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private LibraryBrowseService _libraryBrowseService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _libraryBrowseService = new LibraryBrowseService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        [TestCase(AlbumSort.RecentlyAdded, NavidromeAlbumListType.Newest)]
        [TestCase(AlbumSort.Alphabetical, NavidromeAlbumListType.AlphabeticalByName)]
        [TestCase(AlbumSort.RecentlyPlayed, NavidromeAlbumListType.Recent)]
        [TestCase(AlbumSort.MostPlayed, NavidromeAlbumListType.Frequent)]
        public async Task GetAlbums_ShouldAskNavidromeForTheMatchingList(AlbumSort sort, string expectedType)
        {
            // Act
            var result = await _libraryBrowseService.GetAlbums(sort, 0, 20);

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.GetAlbumList(It.IsAny<NavidromeCredentials>(), expectedType, 20, 0), Times.Once);
        }

        [Test]
        public async Task GetAlbums_WhenPageIsFull_ShouldReportMore()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbumList(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 2, 4)).ReturnsAsync(
            [
                new NavidromeAlbum { Id = "al-5", Name = "Five" },
                new NavidromeAlbum { Id = "al-6", Name = "Six" }
            ]);

            // Act
            var result = await _libraryBrowseService.GetAlbums(AlbumSort.RecentlyAdded, 4, 2);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Albums.Select(x => x.Id), Is.EqualTo(new[] { "al-5", "al-6" }));
            Assert.That(result.Value.HasMore, Is.True);
        }

        [Test]
        public async Task GetAlbums_WhenPageIsShort_ShouldReportNoMore()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbumList(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 20, 0)).ReturnsAsync([new NavidromeAlbum { Id = "al-1", Name = "One" }]);

            // Act
            var result = await _libraryBrowseService.GetAlbums(AlbumSort.RecentlyAdded, 0, 20);

            // Assert
            Assert.That(result.Value.HasMore, Is.False);
        }

        [TestCase(0, 0)]
        [TestCase(0, 501)]
        [TestCase(-1, 20)]
        public async Task GetAlbums_WithInvalidPage_ShouldReturnBadRequest(int offset, int size)
        {
            // Act
            var result = await _libraryBrowseService.GetAlbums(AlbumSort.RecentlyAdded, offset, size);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Page size must be between 1 and 500"));
        }

        [Test]
        public async Task GetAlbum_ShouldOrderSongsByDiscThenTrack()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-1")).ReturnsAsync(new NavidromeAlbum
            {
                Id = "al-1",
                Name = "Double Album",
                Artist = "Artist",
                Starred = DateTime.UtcNow,
                Song =
                [
                    new NavidromeSong { Id = "d2t1", Title = "Disc two opener", DiscNumber = 2, Track = 1 },
                    new NavidromeSong { Id = "d1t2", Title = "Second", DiscNumber = 1, Track = 2 },
                    new NavidromeSong { Id = "d1t1", Title = "First", DiscNumber = 1, Track = 1 }
                ]
            });

            // Act
            var result = await _libraryBrowseService.GetAlbum("al-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Double Album"));
            Assert.That(result.Value.IsFavourite, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "d1t1", "d1t2", "d2t1" }));
        }

        [Test]
        public async Task GetAlbum_ShouldListEveryGenreOnce()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-1")).ReturnsAsync(new NavidromeAlbum
            {
                Id = "al-1",
                Name = "Northbound",
                Genre = "Folk",
                Genres = [new NavidromeItemGenre { Name = "Folk" }, new NavidromeItemGenre { Name = "Rock" }, new NavidromeItemGenre { Name = "Folk" }, new NavidromeItemGenre { Name = " " }]
            });

            // Act
            var result = await _libraryBrowseService.GetAlbum("al-1");

            // Assert
            Assert.That(result.Value.Genres, Is.EqualTo(new[] { "Folk", "Rock" }));
        }

        [Test]
        public async Task GetAlbum_WhenNavidromeSendsOnlyOneGenre_ShouldUseIt()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-1")).ReturnsAsync(new NavidromeAlbum { Id = "al-1", Name = "Northbound", Genre = "Folk" });
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-2")).ReturnsAsync(new NavidromeAlbum { Id = "al-2", Name = "Untagged" });

            // Act
            var tagged = await _libraryBrowseService.GetAlbum("al-1");
            var untagged = await _libraryBrowseService.GetAlbum("al-2");

            // Assert
            Assert.That(tagged.Value.Genres, Is.EqualTo(new[] { "Folk" }));
            Assert.That(untagged.Value.Genres, Is.Empty);
        }

        [Test]
        public async Task GetAlbum_WhenAlbumMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _libraryBrowseService.GetAlbum("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Album not found"));
        }

        [Test]
        public async Task GetArtists_ShouldSortByName()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromeArtist { Id = "ar-2", Name = "Zebra" },
                new NavidromeArtist { Id = "ar-1", Name = "Aardvark" }
            ]);

            // Act
            var artists = await _libraryBrowseService.GetArtists();

            // Assert
            Assert.That(artists.Artists.Select(x => x.Id), Is.EqualTo(new[] { "ar-1", "ar-2" }));
        }

        [Test]
        public async Task GetArtist_ShouldRankPopularSongsByPlays()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "ar-1")).ReturnsAsync(new NavidromeArtist
            {
                Id = "ar-1",
                Name = "Artist",
                AlbumCount = 1,
                Album = [new NavidromeAlbum { Id = "al-1", Name = "Album" }]
            });
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-1")).ReturnsAsync(new NavidromeAlbum
            {
                Id = "al-1",
                Name = "Album",
                Song =
                [
                    new NavidromeSong { Id = "s-1", Title = "Rarely", PlayCount = 1 },
                    new NavidromeSong { Id = "s-2", Title = "Often", PlayCount = 30 },
                    new NavidromeSong { Id = "s-3", Title = "Never" }
                ]
            });

            // Act
            var result = await _libraryBrowseService.GetArtist("ar-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.PopularSongs.Select(x => x.Id), Is.EqualTo(new[] { "s-2", "s-1", "s-3" }));
            Assert.That(result.Value.Albums.Single().Id, Is.EqualTo("al-1"));
        }

        [Test]
        public async Task GetArtist_WhenArtistMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _libraryBrowseService.GetArtist("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Artist not found"));
        }

        [Test]
        public async Task GetLikedSongs_ShouldReturnStarredSongs()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetStarred(It.IsAny<NavidromeCredentials>())).ReturnsAsync(new NavidromeSearchResult
            {
                Song = [new NavidromeSong { Id = "s-1", Title = "Liked", Starred = DateTime.UtcNow }]
            });

            // Act
            var liked = await _libraryBrowseService.GetLikedSongs();

            // Assert
            Assert.That(liked.Songs.Single().Id, Is.EqualTo("s-1"));
            Assert.That(liked.Songs.Single().IsFavourite, Is.True);
        }
    }
}
