using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Domain.Services.Library;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Library
{
    [TestFixture]
    public class LibraryGenresServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private LibraryGenresService _libraryGenresService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _navidromeClient.Setup(x => x.GetGenres(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromeGenre { Value = "Jazz", SongCount = 5, AlbumCount = 1 },
                new NavidromeGenre { Value = "Folk", SongCount = 13, AlbumCount = 2 },
                new NavidromeGenre { Value = "Electronic", SongCount = 13, AlbumCount = 2 },
                new NavidromeGenre { Value = "", SongCount = 3, AlbumCount = 1 },
                new NavidromeGenre { Value = "Polka", SongCount = 0, AlbumCount = 0 }
            ]);
            var currentUserHelper = MockFactory.CreateCurrentUserHelper(_userId).Object;
            _libraryGenresService = new LibraryGenresService(_navidromeClient.Object, new BlocklistService(DbContext, currentUserHelper), currentUserHelper);
        }

        [Test]
        public async Task GetGenres_ShouldSortBiggestFirstAndDropEmptyGenres()
        {
            // Act
            var result = await _libraryGenresService.GetGenres();

            // Assert
            Assert.That(result.Genres.Select(x => x.Name), Is.EqualTo(new[] { "Electronic", "Folk", "Jazz" }));
            Assert.That(result.Genres[1].SongCount, Is.EqualTo(13));
            Assert.That(result.Genres[1].AlbumCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GetGenre_ShouldReturnItsCounts()
        {
            // Act
            var result = await _libraryGenresService.GetGenre("Folk");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Folk"));
            Assert.That(result.Value.SongCount, Is.EqualTo(13));
            Assert.That(result.Value.AlbumCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GetGenre_WithDifferentCase_ShouldReturnNavidromesSpelling()
        {
            // Act
            var result = await _libraryGenresService.GetGenre("jazz");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Jazz"));
        }

        [Test]
        public async Task GetGenre_WhenGenreMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _libraryGenresService.GetGenre("Sea Shanties");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Genre not found"));
        }

        [Test]
        public async Task GetGenre_WhenBlank_ShouldReturnBadRequest()
        {
            // Act
            var result = await _libraryGenresService.GetGenre(" ");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Choose a genre"));
        }

        [Test]
        public async Task GetGenreAlbums_WhenPageIsFull_ShouldReportMore()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbumsByGenre(It.IsAny<NavidromeCredentials>(), "Folk", 2, 4)).ReturnsAsync(
            [
                new NavidromeAlbum { Id = "al-2", Name = "Saltwater Hymns", Year = 2023 },
                new NavidromeAlbum { Id = "al-6", Name = "Northbound", Year = 1998 }
            ]);

            // Act
            var result = await _libraryGenresService.GetGenreAlbums("Folk", 4, 2);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Albums.Select(x => x.Id), Is.EqualTo(new[] { "al-2", "al-6" }));
            Assert.That(result.Value.HasMore, Is.True);
        }

        [Test]
        public async Task GetGenreAlbums_WhenPageIsShort_ShouldReportNoMore()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbumsByGenre(It.IsAny<NavidromeCredentials>(), "Folk", 60, 0)).ReturnsAsync([new NavidromeAlbum { Id = "al-2", Name = "Saltwater Hymns" }]);

            // Act
            var result = await _libraryGenresService.GetGenreAlbums("Folk", 0, 60);

            // Assert
            Assert.That(result.Value.HasMore, Is.False);
        }

        [TestCase("Folk", 0, 0, "Page size must be between 1 and 500")]
        [TestCase("Folk", -1, 20, "Page size must be between 1 and 500")]
        [TestCase("Folk", 0, 501, "Page size must be between 1 and 500")]
        [TestCase("", 0, 20, "Choose a genre")]
        public async Task GetGenreAlbums_WithInvalidRequest_ShouldReturnBadRequest(string genre, int offset, int size, string expectedError)
        {
            // Act
            var result = await _libraryGenresService.GetGenreAlbums(genre, offset, size);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo(expectedError));
        }

        [Test]
        public async Task GetGenreSongs_ShouldReturnThePageAndWhetherThereIsMore()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetSongsByGenre(It.IsAny<NavidromeCredentials>(), "Jazz", 2, 0)).ReturnsAsync(
            [
                new NavidromeSong { Id = "s-1", Title = "Dial Tone", Artist = "Juno Grey" },
                new NavidromeSong { Id = "s-2", Title = "After Hours", Artist = "Juno Grey" }
            ]);
            _navidromeClient.Setup(x => x.GetSongsByGenre(It.IsAny<NavidromeCredentials>(), "Jazz", 2, 2)).ReturnsAsync([new NavidromeSong { Id = "s-3", Title = "Sign Off" }]);

            // Act
            var first = await _libraryGenresService.GetGenreSongs("Jazz", 0, 2);
            var last = await _libraryGenresService.GetGenreSongs("Jazz", 2, 2);

            // Assert
            Assert.That(first.Value.Songs.Select(x => x.Title), Is.EqualTo(new[] { "Dial Tone", "After Hours" }));
            Assert.That(first.Value.HasMore, Is.True);
            Assert.That(last.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-3" }));
            Assert.That(last.Value.HasMore, Is.False);
        }

        [TestCase(" ", 0, 20, "Choose a genre")]
        [TestCase("Jazz", 0, 501, "Page size must be between 1 and 500")]
        public async Task GetGenreSongs_WithInvalidRequest_ShouldReturnBadRequest(string genre, int offset, int size, string expectedError)
        {
            // Act
            var result = await _libraryGenresService.GetGenreSongs(genre, offset, size);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo(expectedError));
        }

        [Test]
        public async Task GetGenreShuffle_ShouldAskForRandomSongsInTheGenre()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 200, "Jazz", null, null)).ReturnsAsync([new NavidromeSong { Id = "s-2", Title = "After Hours" }]);

            // Act
            var result = await _libraryGenresService.GetGenreShuffle("Jazz");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-2" }));
        }

        [Test]
        public async Task GetGenreShuffle_ShouldLeaveOutBlockedSongsAndArtists()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-1", "Nope");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Song, "s-3", "Skip Me", "Fine");
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 200, "Jazz", null, null)).ReturnsAsync(
            [
                new NavidromeSong { Id = "s-1", Title = "Keep", Artist = "Fine" },
                new NavidromeSong { Id = "s-2", Title = "Blocked Artist", Artist = "Nope", ArtistId = "ar-1" },
                new NavidromeSong { Id = "s-3", Title = "Skip Me", Artist = "Fine" }
            ]);

            // Act
            var result = await _libraryGenresService.GetGenreShuffle("Jazz");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1" }));
        }

        [Test]
        public async Task GetGenreShuffle_WhenEverySongIsBlocked_ShouldReturnNotFound()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-1", "Nope");
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 200, "Jazz", null, null)).ReturnsAsync(
                [new NavidromeSong { Id = "s-1", Title = "Blocked", Artist = "Nope", ArtistId = "ar-1" }]);

            // Act
            var result = await _libraryGenresService.GetGenreShuffle("Jazz");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("There are no songs in this genre"));
        }

        [Test]
        public async Task GetGenreShuffle_WhenGenreHasNoSongs_ShouldReturnNotFound()
        {
            // Act
            var result = await _libraryGenresService.GetGenreShuffle("Sea Shanties");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("There are no songs in this genre"));
        }

        [Test]
        public async Task GetGenreShuffle_WhenBlank_ShouldReturnBadRequest()
        {
            // Act
            var result = await _libraryGenresService.GetGenreShuffle("");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Choose a genre"));
        }
    }
}
