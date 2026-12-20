using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Playlists;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Playlists
{
    [TestFixture]
    public class PlaylistsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private PlaylistsService _playlistsService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _playlistsService = new PlaylistsService(DbContext, _navidromeClient.Object, MockFactory.CreateCurrentUserHelper(_userId).Object);
        }

        [Test]
        public async Task GetPlaylists_ShouldSortByName()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetPlaylists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromePlaylist { Id = "pl-2", Name = "Workout" },
                new NavidromePlaylist { Id = "pl-1", Name = "Chill" }
            ]);

            // Act
            var playlists = await _playlistsService.GetPlaylists();

            // Assert
            Assert.That(playlists.Playlists.Select(x => x.Id), Is.EqualTo(new[] { "pl-1", "pl-2" }));
        }

        [Test]
        public async Task GetPlaylists_ShouldSortByNameIgnoringCase()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetPlaylists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromePlaylist { Id = "pl-1", Name = "beach" },
                new NavidromePlaylist { Id = "pl-2", Name = "Autumn" },
                new NavidromePlaylist { Id = "pl-3", Name = "Christmas" }
            ]);

            // Act
            var playlists = await _playlistsService.GetPlaylists();

            // Assert
            Assert.That(playlists.Playlists.Select(x => x.Id), Is.EqualTo(new[] { "pl-2", "pl-1", "pl-3" }));
        }

        [Test]
        public async Task GetPlaylists_ShouldIncludeWhenEachWasMadeAndLastPlayed()
        {
            // Arrange
            var created = new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
            var played = new DateTime(2026, 12, 19, 18, 30, 0, DateTimeKind.Utc);
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Playlist, "pl-1", "Chill", played);
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Album, "pl-2", "An album with the same id", played);
            _navidromeClient.Setup(x => x.GetPlaylists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromePlaylist { Id = "pl-1", Name = "Chill", Created = created },
                new NavidromePlaylist { Id = "pl-2", Name = "Workout" }
            ]);

            // Act
            var playlists = await _playlistsService.GetPlaylists();

            // Assert
            Assert.That(playlists.Playlists[0].CreatedAt, Is.EqualTo(created));
            Assert.That(playlists.Playlists[0].LastPlayedAt, Is.EqualTo(played));
            Assert.That(playlists.Playlists[1].CreatedAt, Is.Null);
            Assert.That(playlists.Playlists[1].LastPlayedAt, Is.Null);
        }

        [Test]
        public async Task GetPlaylists_ShouldOnlyUseTheUsersOwnPlays()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "someoneelse");
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, other.Id, RecentlyPlayedKind.Playlist, "pl-1", "Chill", DateTime.UtcNow);
            _navidromeClient.Setup(x => x.GetPlaylists(It.IsAny<NavidromeCredentials>())).ReturnsAsync([new NavidromePlaylist { Id = "pl-1", Name = "Chill" }]);

            // Act
            var playlists = await _playlistsService.GetPlaylists();

            // Assert
            Assert.That(playlists.Playlists[0].LastPlayedAt, Is.Null);
        }

        [Test]
        public async Task GetPlaylist_WhenOwnedByUser_ShouldBeEditableAndTotalTheSongs()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), "pl-1")).ReturnsAsync(new NavidromePlaylist
            {
                Id = "pl-1",
                Name = "Chill",
                Owner = "TestUser",
                Entry =
                [
                    new NavidromeSong { Id = "s-1", Title = "One", Duration = 200 },
                    new NavidromeSong { Id = "s-2", Title = "Two", Duration = 100 }
                ]
            });

            // Act
            var result = await _playlistsService.GetPlaylist("pl-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.CanEdit, Is.True);
            Assert.That(result.Value.SongCount, Is.EqualTo(2));
            Assert.That(result.Value.DurationSeconds, Is.EqualTo(300));
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1", "s-2" }));
        }

        [Test]
        public async Task GetPlaylist_WhenSharedBySomeoneElse_ShouldNotBeEditable()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), "pl-1")).ReturnsAsync(new NavidromePlaylist { Id = "pl-1", Name = "Theirs", Owner = "someone-else" });

            // Act
            var result = await _playlistsService.GetPlaylist("pl-1");

            // Assert
            Assert.That(result.Value.CanEdit, Is.False);
            Assert.That(result.Value.OwnerName, Is.EqualTo("someone-else"));
        }

        [Test]
        public async Task GetPlaylist_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playlistsService.GetPlaylist("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }
    }
}
