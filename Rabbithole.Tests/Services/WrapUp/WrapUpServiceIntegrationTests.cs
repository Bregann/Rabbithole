using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Domain.Services.WrapUp;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.WrapUp
{
    [TestFixture]
    public class WrapUpServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

        private Mock<INavidromeClient> _navidromeClient = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();

            // A library that finds nothing by name unless a test sets it up
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(new NavidromeSearchResult());
        }

        private WrapUpService CreateService(int userId)
        {
            var currentUserHelper = MockFactory.CreateCurrentUserHelper(userId);
            var libraryService = new WrapUpLibraryService(_navidromeClient.Object, new LibraryMatchService(_navidromeClient.Object, currentUserHelper.Object), currentUserHelper.Object);

            return new WrapUpService(new ListenHistoryService(DbContext, currentUserHelper.Object), new WrapUpStatsCalculator(), libraryService, MockFactory.CreateTimeProvider(_now).Object);
        }

        [Test]
        public async Task GetWrapUpYears_ShouldReturnTheYearsAndWhetherListenBrainzIsStillImporting()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "linked", listenBrainzUsername: "rob");
            await TestDatabaseSeedHelper.SeedListen(DbContext, user.Id, new DateTime(2025, 12, 31, 23, 30, 0));
            await TestDatabaseSeedHelper.SeedListen(DbContext, user.Id, new DateTime(2026, 4, 1));

            // Act
            var result = await CreateService(user.Id).GetWrapUpYears("Europe/Berlin");

            // Assert
            Assert.That(result.Years.Select(x => x.Year), Is.EqualTo(new[] { 2026 }), "23:30 UTC on New Year's Eve is 2026 in Berlin");
            Assert.That(result.Years[0].ListenCount, Is.EqualTo(2));
            Assert.That(result.ImportingListenBrainz, Is.True);
        }

        [TestCase(1999)]
        [TestCase(2027)]
        public async Task GetWrapUp_WhenTheYearIsOutOfRange_ShouldReturnBadRequest(int year)
        {
            // Act
            var result = await CreateService(_userId).GetWrapUp(year, "Europe/London");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo($"There's no wrap-up for {year}"));
        }

        [Test]
        public async Task GetWrapUp_WhenTheYearHasStartedInTheTimeZone_ShouldAllowIt()
        {
            // Arrange: it's already 2027 in Kiritimati at 12:00 UTC on 31 December
            var service = new WrapUpService(
                new ListenHistoryService(DbContext, MockFactory.CreateCurrentUserHelper(_userId).Object),
                new WrapUpStatsCalculator(),
                new WrapUpLibraryService(_navidromeClient.Object, new LibraryMatchService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper(_userId).Object), MockFactory.CreateCurrentUserHelper(_userId).Object),
                MockFactory.CreateTimeProvider(new DateTime(2026, 12, 31, 12, 0, 0)).Object);

            // Act
            var result = await service.GetWrapUp(2027, "Pacific/Kiritimati");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.IsFinished, Is.False);
        }

        [Test]
        public async Task GetWrapUp_WithListens_ShouldReturnTheYearWithLibraryItems()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1"))
                .ReturnsAsync(new NavidromeSong { Id = "s-1", Title = "Harbour Lights", Artist = "The Lowlands", Album = "Paper Moons", AlbumId = "al-1", Duration = 180 });
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-1")).ReturnsAsync(new NavidromeAlbum { Id = "al-1", Name = "Paper Moons", Artist = "The Lowlands" });
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "ar-1")).ReturnsAsync(new NavidromeArtist { Id = "ar-1", Name = "The Lowlands" });
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 3, 1, 20, 0, 0), songId: "s-1", albumId: "al-1", artistId: "ar-1");
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 3, 2, 20, 0, 0), songId: "s-1", albumId: "al-1", artistId: "ar-1");
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 1, 5, 8, 0, 0), "Unknown Song", "Unknown Artist", null, 120, ListenSource.ListenBrainz);
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2025, 6, 1), "Last year");

            // Act
            var result = await CreateService(_userId).GetWrapUp(2026, "Europe/London");

            // Assert
            Assert.That(result.Success, Is.True);
            var wrapUp = result.Value!;
            Assert.That(wrapUp.Year, Is.EqualTo(2026));
            Assert.That(wrapUp.IsFinished, Is.False);
            Assert.That(wrapUp.ListenCount, Is.EqualTo(3));
            Assert.That(wrapUp.Minutes, Is.EqualTo(8));
            Assert.That(wrapUp.TopSongs.Select(x => x.Title), Is.EqualTo(new[] { "Harbour Lights", "Unknown Song" }));
            Assert.That(wrapUp.TopSongs[0].ListenCount, Is.EqualTo(2));
            Assert.That(wrapUp.TopSongs[0].Minutes, Is.EqualTo(6));
            Assert.That(wrapUp.TopSongs[0].Song!.Id, Is.EqualTo("s-1"));
            Assert.That(wrapUp.TopSongs[1].Song, Is.Null, "not in the library");
            Assert.That(wrapUp.TopAlbums.Single().Album!.Id, Is.EqualTo("al-1"));
            Assert.That(wrapUp.TopArtists[0].Artist!.Id, Is.EqualTo("ar-1"));
            Assert.That(wrapUp.TopArtists[1].Artist, Is.Null);
            Assert.That(wrapUp.Months[2].ListenCount, Is.EqualTo(2));
            Assert.That(wrapUp.HourMinutes[20], Is.EqualTo(6));
            Assert.That(wrapUp.FirstListen!.Title, Is.EqualTo("Unknown Song"));
            Assert.That(wrapUp.LongestStreak!.Days, Is.EqualTo(2));
        }

        [Test]
        public async Task GetWrapUp_ForAFinishedYear_ShouldSayItsFinished()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2025, 6, 1));

            // Act
            var result = await CreateService(_userId).GetWrapUp(2025, null);

            // Assert
            Assert.That(result.Value!.IsFinished, Is.True);
            Assert.That(result.Value.ListenCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GetWrapUp_WhenNothingWasPlayed_ShouldReturnAnEmptyYear()
        {
            // Act
            var result = await CreateService(_userId).GetWrapUp(2026, "Europe/London");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.ListenCount, Is.Zero);
            Assert.That(result.Value.TopSongs, Is.Empty);
            Assert.That(result.Value.Months, Has.Length.EqualTo(12));
        }
    }
}
