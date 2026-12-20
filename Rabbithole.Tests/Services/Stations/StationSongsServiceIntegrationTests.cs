using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Domain.Services.Radio;
using Rabbithole.Domain.Services.Stations;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Stations
{
    [TestFixture]
    public class StationSongsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private StationSongsService _stationSongsService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();
            var currentUserHelper = MockFactory.CreateCurrentUserHelper(_userId).Object;
            _stationSongsService = new StationSongsService(_navidromeClient.Object, new RadioSongFilterService(DbContext, new BlocklistService(DbContext, currentUserHelper), currentUserHelper), currentUserHelper);
        }

        private static NavidromeSong[] Songs(int count, string artist = "Artist") =>
            [.. Enumerable.Range(1, count).Select(i => new NavidromeSong { Id = $"s-{i}", Title = $"Song {i}", Artist = $"{artist} {i % 4}" })];

        [Test]
        public async Task GetSongs_ForTheLibrary_ShouldBeRabbitholeRadioWithABatchOfRandomSongs()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 35)).ReturnsAsync(Songs(35));

            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Library, null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Rabbithole Radio"));
            Assert.That(result.Value.Key, Is.EqualTo("library"));
            Assert.That(result.Value.Songs, Has.Length.EqualTo(25));
            Assert.That(result.Value.Songs.Zip(result.Value.Songs.Skip(1)), Has.None.Matches<(NavidromeSong A, NavidromeSong B)>(x => x.A.Artist == x.B.Artist));
        }

        [Test]
        public async Task GetSongs_ShouldLeaveOutBlockedArtistsAndLiveSongsWhenRadioSkipsThem()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-1", "Nope");
            await DbContext.Users.Where(x => x.Id == _userId).ExecuteUpdateAsync(x => x.SetProperty(u => u.RadioSkipsLiveSongs, true));
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), It.IsAny<int>())).ReturnsAsync(
            [
                new NavidromeSong { Id = "s-1", Title = "Keep", Artist = "Fine" },
                new NavidromeSong { Id = "s-2", Title = "Blocked", Artist = "Nope" },
                new NavidromeSong { Id = "s-3", Title = "Song (Live)", Artist = "Fine" }
            ]);

            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Library, null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1" }));
        }

        [Test]
        public async Task GetSongs_WhenTheLibraryIsEmpty_ShouldReturnNotFound()
        {
            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Library, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Your library is empty"));
        }

        [Test]
        public async Task GetSongs_ForAGenre_ShouldAskForItsSongs()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 35, "Rock", null, null)).ReturnsAsync(Songs(5));

            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Genre, "Rock");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Rock Radio"));
            Assert.That(result.Value.Key, Is.EqualTo("genre:rock"));
            Assert.That(result.Value.Songs, Has.Length.EqualTo(5));
        }

        [Test]
        public async Task GetSongs_ForAGenreWithNoSongs_ShouldReturnNotFound()
        {
            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Genre, "Polka");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("There are no songs in this genre"));
        }

        [Test]
        public async Task GetSongs_ForNoGenre_ShouldFail()
        {
            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Genre, " ");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Choose a genre"));
        }

        [TestCase("1990", "90s Radio", 1990, 1999)]
        [TestCase("2010", "2010s Radio", 2010, 2019)]
        public async Task GetSongs_ForADecade_ShouldAskForItsYears(string decade, string name, int fromYear, int toYear)
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 35, null, fromYear, toYear)).ReturnsAsync(Songs(3));

            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Decade, decade);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo(name));
            Assert.That(result.Value.Key, Is.EqualTo($"decade:{decade}"));
        }

        [TestCase("1995")]
        [TestCase("eighties")]
        [TestCase(null)]
        [TestCase("1800")]
        public async Task GetSongs_ForABadDecade_ShouldFail(string? decade)
        {
            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Decade, decade);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Choose a decade"));
        }

        [Test]
        public async Task GetSongs_ForADecadeWithNothing_ShouldReturnNotFound()
        {
            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Decade, "1960");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("There's nothing from the 60s in your library"));
        }

        [Test]
        public async Task GetSongs_ForAPlaylist_ShouldShuffleEverythingInItEvenBlockedSongs()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-1", "Artist 1");
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), "pl-1"))
                .ReturnsAsync(new NavidromePlaylist { Id = "pl-1", Name = "Gym", Entry = Songs(30) });

            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Playlist, "pl-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Gym Radio"));
            Assert.That(result.Value.Key, Is.EqualTo("playlist:pl-1"));
            Assert.That(result.Value.Songs, Has.Length.EqualTo(25));
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.Unique);
        }

        [Test]
        public async Task GetSongs_ForAMissingPlaylist_ShouldReturnNotFound()
        {
            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Playlist, "missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }

        [Test]
        public async Task GetSongs_ForAnEmptyPlaylist_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), "pl-1")).ReturnsAsync(new NavidromePlaylist { Id = "pl-1", Name = "Empty" });

            // Act
            var result = await _stationSongsService.GetSongs(StationKind.Playlist, "pl-1");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("This playlist is empty"));
        }
    }
}
