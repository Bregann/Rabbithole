using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.WrapUp.Requests;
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
    public class WrapUpPlaylistServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private WrapUpPlaylistService _wrapUpPlaylistService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();

            // A library that finds nothing by name unless a test sets it up
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(new NavidromeSearchResult());
            var currentUserHelper = MockFactory.CreateCurrentUserHelper(_userId);
            var libraryService = new WrapUpLibraryService(_navidromeClient.Object, new LibraryMatchService(_navidromeClient.Object, currentUserHelper.Object), currentUserHelper.Object);
            _wrapUpPlaylistService = new WrapUpPlaylistService(new ListenHistoryService(DbContext, currentUserHelper.Object), new WrapUpStatsCalculator(), libraryService, _navidromeClient.Object, currentUserHelper.Object);
        }

        private void SetUpSong(string id, string title)
        {
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), id)).ReturnsAsync(new NavidromeSong { Id = id, Title = title, Artist = "The Lowlands", Duration = 180 });
        }

        /// <summary>One listen each, an hour apart, so the songs rank in the order they're seeded</summary>
        private async Task SeedRankedSongs(int count, Func<int, bool> inLibrary)
        {
            for (var i = 0; i < count; i++)
            {
                if (inLibrary(i))
                {
                    SetUpSong($"s-{i}", $"Song {i}");
                }

                await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 3, 1).AddHours(i), $"Song {i}", songId: $"s-{i}");
            }

            _navidromeClient.Setup(x => x.CreatePlaylist(It.IsAny<NavidromeCredentials>(), "Your top songs 2026", It.IsAny<string[]>()))
                .ReturnsAsync(new NavidromePlaylist { Id = "pl-1", Name = "Your top songs 2026" });
        }

        private async Task SeedListens(string title, string songId, int count)
        {
            for (var i = 0; i < count; i++)
            {
                await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 3, 1).AddHours(i), title, songId: songId);
            }
        }

        [Test]
        public async Task SaveTopSongs_WhenNothingWasPlayed_ShouldReturnNotFound()
        {
            // Act
            var result = await _wrapUpPlaylistService.SaveTopSongs(new SaveWrapUpPlaylistRequest { Year = 2026, TimeZone = "Europe/London" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("You haven't listened to anything in 2026"));
        }

        [Test]
        public async Task SaveTopSongs_WhenNoneOfTheSongsAreInTheLibrary_ShouldReturnBadRequest()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 3, 1), "Gone", source: ListenSource.ListenBrainz);

            // Act
            var result = await _wrapUpPlaylistService.SaveTopSongs(new SaveWrapUpPlaylistRequest { Year = 2026 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("None of your top songs from 2026 are in your library"));
        }

        [Test]
        public async Task SaveTopSongs_ShouldCreateAPlaylistOfTheMostPlayedFirst()
        {
            // Arrange
            SetUpSong("s-1", "Harbour Lights");
            SetUpSong("s-2", "Tidewater");
            await SeedListens("Tidewater", "s-2", 1);
            await SeedListens("Harbour Lights", "s-1", 3);
            _navidromeClient.Setup(x => x.CreatePlaylist(It.IsAny<NavidromeCredentials>(), "Your top songs 2026", It.IsAny<string[]>()))
                .ReturnsAsync(new NavidromePlaylist { Id = "pl-1", Name = "Your top songs 2026" });

            // Act
            var result = await _wrapUpPlaylistService.SaveTopSongs(new SaveWrapUpPlaylistRequest { Year = 2026 });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.PlaylistId, Is.EqualTo("pl-1"));
            Assert.That(result.Value.Name, Is.EqualTo("Your top songs 2026"));
            Assert.That(result.Value.SongCount, Is.EqualTo(2));
            _navidromeClient.Verify(x => x.CreatePlaylist(It.IsAny<NavidromeCredentials>(), "Your top songs 2026", new[] { "s-1", "s-2" }), Times.Once);
        }

        [Test]
        public async Task SaveTopSongs_WhenMoreThan100SongsWerePlayed_ShouldSaveTheTop100()
        {
            // Arrange
            await SeedRankedSongs(120, _ => true);

            // Act
            var result = await _wrapUpPlaylistService.SaveTopSongs(new SaveWrapUpPlaylistRequest { Year = 2026 });

            // Assert
            var expected = Enumerable.Range(0, 100).Select(i => $"s-{i}").ToArray();
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.SongCount, Is.EqualTo(100));
            _navidromeClient.Verify(x => x.CreatePlaylist(It.IsAny<NavidromeCredentials>(), "Your top songs 2026", expected), Times.Once);
            _navidromeClient.Verify(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-100"), Times.Never);
        }

        [Test]
        public async Task SaveTopSongs_WhenSomeTopSongsArentInTheLibrary_ShouldFillUpFromFurtherDown()
        {
            // Arrange
            await SeedRankedSongs(115, i => i >= 10);

            // Act
            var result = await _wrapUpPlaylistService.SaveTopSongs(new SaveWrapUpPlaylistRequest { Year = 2026 });

            // Assert
            var expected = Enumerable.Range(10, 100).Select(i => $"s-{i}").ToArray();
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.SongCount, Is.EqualTo(100));
            _navidromeClient.Verify(x => x.CreatePlaylist(It.IsAny<NavidromeCredentials>(), "Your top songs 2026", expected), Times.Once);
        }

        [Test]
        public async Task SaveTopSongs_WhenSavedBefore_ShouldReplaceThatPlaylistsSongs()
        {
            // Arrange
            SetUpSong("s-1", "Harbour Lights");
            await SeedListens("Harbour Lights", "s-1", 2);
            _navidromeClient.Setup(x => x.GetPlaylists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromePlaylist { Id = "pl-other", Name = "Your top songs 2026", Owner = "someoneelse" },
                new NavidromePlaylist { Id = "pl-mine", Name = "Your top songs 2026", Owner = "testuser" }
            ]);
            _navidromeClient.Setup(x => x.ReplacePlaylistSongs(It.IsAny<NavidromeCredentials>(), "pl-mine", It.IsAny<string[]>())).ReturnsAsync(true);

            // Act
            var result = await _wrapUpPlaylistService.SaveTopSongs(new SaveWrapUpPlaylistRequest { Year = 2026 });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value!.PlaylistId, Is.EqualTo("pl-mine"));
            _navidromeClient.Verify(x => x.ReplacePlaylistSongs(It.IsAny<NavidromeCredentials>(), "pl-mine", new[] { "s-1" }), Times.Once);
            _navidromeClient.Verify(x => x.CreatePlaylist(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<string[]>()), Times.Never);
        }

        [Test]
        public async Task SaveTopSongs_WhenNavidromeDoesntReturnTheNewPlaylist_ShouldThrow()
        {
            // Arrange
            SetUpSong("s-1", "Harbour Lights");
            await SeedListens("Harbour Lights", "s-1", 1);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _wrapUpPlaylistService.SaveTopSongs(new SaveWrapUpPlaylistRequest { Year = 2026 }));
        }
    }
}
