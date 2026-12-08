using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Library;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Library
{
    [TestFixture]
    public class LibraryYearsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private LibraryYearsService _libraryYearsService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _libraryYearsService = new LibraryYearsService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        [Test]
        public async Task GetYears_ShouldGroupAlbumsIntoDecadesNewestFirst()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbumsByYear(It.IsAny<NavidromeCredentials>(), 1, 9999, 500, 0)).ReturnsAsync(
            [
                new NavidromeAlbum { Id = "al-6", Name = "Northbound", Year = 1998, CoverArt = "al-6", PlayCount = 33 },
                new NavidromeAlbum { Id = "al-8", Name = "Paper Boats", Year = 2009, CoverArt = "al-8" },
                new NavidromeAlbum { Id = "al-7", Name = "Glass Harbour", Year = 2014, CoverArt = "al-7", PlayCount = 69 },
                new NavidromeAlbum { Id = "al-9", Name = "B-Sides", Year = 2014, CoverArt = "al-9", PlayCount = 3 },
                new NavidromeAlbum { Id = "al-10", Name = "Demos", Year = 2016 }
            ]);

            // Act
            var result = await _libraryYearsService.GetYears();

            // Assert
            Assert.That(result.Decades.Select(x => x.Decade), Is.EqualTo(new[] { 2010, 2000, 1990 }));
            var tens = result.Decades[0];
            Assert.That(tens.AlbumCount, Is.EqualTo(3));
            Assert.That(tens.CoverArtIds, Is.EqualTo(new[] { "al-7", "al-9" }));
            Assert.That(tens.Years.Select(x => (x.Year, x.AlbumCount)), Is.EqualTo(new[] { (2014, 2), (2016, 1) }));
        }

        [Test]
        public async Task GetYears_ShouldReadEveryPageAndSkipAlbumsWithNoYear()
        {
            // Arrange
            var fullPage = Enumerable.Range(1, 500).Select(i => new NavidromeAlbum { Id = $"al-{i}", Name = $"Album {i}", Year = 1990 + (i % 10) }).ToArray();
            _navidromeClient.Setup(x => x.GetAlbumsByYear(It.IsAny<NavidromeCredentials>(), 1, 9999, 500, 0)).ReturnsAsync(fullPage);
            _navidromeClient.Setup(x => x.GetAlbumsByYear(It.IsAny<NavidromeCredentials>(), 1, 9999, 500, 500)).ReturnsAsync(
            [
                new NavidromeAlbum { Id = "al-501", Name = "Static Bloom", Year = 2025 },
                new NavidromeAlbum { Id = "al-502", Name = "No Year" },
                new NavidromeAlbum { Id = "al-503", Name = "Zero Year", Year = 0 }
            ]);

            // Act
            var result = await _libraryYearsService.GetYears();

            // Assert
            Assert.That(result.Decades.Select(x => (x.Decade, x.AlbumCount)), Is.EqualTo(new[] { (2020, 1), (1990, 500) }));
            _navidromeClient.Verify(x => x.GetAlbumsByYear(It.IsAny<NavidromeCredentials>(), 1, 9999, 500, 1000), Times.Never);
        }

        [Test]
        public async Task GetYears_WhenLibraryEmpty_ShouldReturnNoDecades()
        {
            // Act
            var result = await _libraryYearsService.GetYears();

            // Assert
            Assert.That(result.Decades, Is.Empty);
        }

        [Test]
        public async Task GetYearAlbums_ShouldReturnTheRangeAndWhetherThereIsMore()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbumsByYear(It.IsAny<NavidromeCredentials>(), 1990, 1999, 1, 0)).ReturnsAsync([new NavidromeAlbum { Id = "al-6", Name = "Northbound", Year = 1998 }]);

            // Act
            var result = await _libraryYearsService.GetYearAlbums(1990, 1999, 0, 1);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Albums.Select(x => x.Year), Is.EqualTo(new int?[] { 1998 }));
            Assert.That(result.Value.HasMore, Is.True);
        }

        [TestCase(1999, 1990)]
        [TestCase(0, 1999)]
        [TestCase(1990, 10000)]
        public async Task GetYearAlbums_WithInvalidRange_ShouldReturnBadRequest(int fromYear, int toYear)
        {
            // Act
            var result = await _libraryYearsService.GetYearAlbums(fromYear, toYear, 0, 60);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That isn't a valid range of years"));
        }

        [TestCase(0, 0)]
        [TestCase(-1, 20)]
        [TestCase(0, 501)]
        public async Task GetYearAlbums_WithInvalidPage_ShouldReturnBadRequest(int offset, int size)
        {
            // Act
            var result = await _libraryYearsService.GetYearAlbums(1994, 1994, offset, size);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Page size must be between 1 and 500"));
        }

        [Test]
        public async Task GetYearSongs_ShouldSortOldestFirstThenByArtistAlbumAndTrack()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 500, null, 1990, 1999)).ReturnsAsync(
            [
                new NavidromeSong { Id = "c", Title = "Timber", Artist = "The Tall Pines", Album = "Northbound", Year = 1998, Track = 2 },
                new NavidromeSong { Id = "d", Title = "Later", Artist = "Ada Wren", Album = "Rain", Year = 1999, Track = 1 },
                new NavidromeSong { Id = "b", Title = "Northern Line", Artist = "The Tall Pines", Album = "Northbound", Year = 1998, Track = 1 },
                new NavidromeSong { Id = "a", Title = "Earlier", Artist = "Ada Wren", Album = "Debut", Year = 1998, Track = 5 }
            ]);

            // Act
            var result = await _libraryYearsService.GetYearSongs(1990, 1999);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "a", "b", "c", "d" }));
            Assert.That(result.Value.IsSample, Is.False);
        }

        [Test]
        public async Task GetYearSongs_WhenNavidromeReturnsAFullBatch_ShouldSayItIsASample()
        {
            // Arrange
            var songs = Enumerable.Range(1, 500).Select(i => new NavidromeSong { Id = $"s-{i}", Title = $"Song {i}", Year = 2014 }).ToArray();
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 500, null, 2010, 2019)).ReturnsAsync(songs);

            // Act
            var result = await _libraryYearsService.GetYearSongs(2010, 2019);

            // Assert
            Assert.That(result.Value.Songs, Has.Length.EqualTo(500));
            Assert.That(result.Value.IsSample, Is.True);
        }

        [Test]
        public async Task GetYearSongs_WithInvalidRange_ShouldReturnBadRequest()
        {
            // Act
            var result = await _libraryYearsService.GetYearSongs(2000, 1990);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That isn't a valid range of years"));
        }
    }
}
