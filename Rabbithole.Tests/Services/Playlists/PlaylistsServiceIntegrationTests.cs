using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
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

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _playlistsService = new PlaylistsService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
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
