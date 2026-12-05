using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Playlists.Requests;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Playlists;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Playlists
{
    [TestFixture]
    public class PlaylistEditServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private PlaylistEditService _playlistEditService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _playlistEditService = new PlaylistEditService(_navidromeClient.Object, MockFactory.CreateCurrentUserHelper().Object);
        }

        private void SetUpPlaylist(params string[] songIds)
        {
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), "pl-1")).ReturnsAsync(new NavidromePlaylist
            {
                Id = "pl-1",
                Name = "Chill",
                Entry = [.. songIds.Select(id => new NavidromeSong { Id = id, Title = id })]
            });
        }

        [Test]
        public async Task CreatePlaylist_ShouldTrimNameAndReturnNewId()
        {
            // Arrange
            _navidromeClient.Setup(x => x.CreatePlaylist(It.IsAny<NavidromeCredentials>(), "Road Trip", new[] { "s-1" })).ReturnsAsync(new NavidromePlaylist { Id = "pl-new", Name = "Road Trip" });

            // Act
            var result = await _playlistEditService.CreatePlaylist(new CreatePlaylistRequest { Name = "  Road Trip ", SongIds = ["s-1"] });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo("pl-new"));
        }

        [Test]
        public async Task CreatePlaylist_WithBlankName_ShouldReturnBadRequest()
        {
            // Act
            var result = await _playlistEditService.CreatePlaylist(new CreatePlaylistRequest { Name = "  " });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Give the playlist a name"));
        }

        [Test]
        public async Task CreatePlaylist_WhenNavidromeReturnsNothing_ShouldThrowExternalServiceException()
        {
            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _playlistEditService.CreatePlaylist(new CreatePlaylistRequest { Name = "Road Trip" }));
        }

        [Test]
        public async Task RenamePlaylist_ShouldSendTrimmedName()
        {
            // Arrange
            _navidromeClient.Setup(x => x.UpdatePlaylist(It.IsAny<NavidromeCredentials>(), "pl-1", "New Name", It.IsAny<string[]>(), It.IsAny<int[]>())).ReturnsAsync(true);

            // Act
            var result = await _playlistEditService.RenamePlaylist(new RenamePlaylistRequest { PlaylistId = "pl-1", Name = " New Name " });

            // Assert
            Assert.That(result.Success, Is.True);
        }

        [Test]
        public async Task RenamePlaylist_WithBlankName_ShouldReturnBadRequest()
        {
            // Act
            var result = await _playlistEditService.RenamePlaylist(new RenamePlaylistRequest { PlaylistId = "pl-1", Name = "" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Give the playlist a name"));
        }

        [Test]
        public async Task RenamePlaylist_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playlistEditService.RenamePlaylist(new RenamePlaylistRequest { PlaylistId = "missing", Name = "Name" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }

        [Test]
        public async Task DeletePlaylist_WhenPlaylistExists_ShouldDeleteIt()
        {
            // Arrange
            _navidromeClient.Setup(x => x.DeletePlaylist(It.IsAny<NavidromeCredentials>(), "pl-1")).ReturnsAsync(true);

            // Act
            var result = await _playlistEditService.DeletePlaylist(new DeletePlaylistRequest { PlaylistId = "pl-1" });

            // Assert
            Assert.That(result.Success, Is.True);
        }

        [Test]
        public async Task DeletePlaylist_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playlistEditService.DeletePlaylist(new DeletePlaylistRequest { PlaylistId = "missing" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }

        [Test]
        public async Task AddSongsToPlaylist_ShouldAppendTheSongs()
        {
            // Arrange
            _navidromeClient.Setup(x => x.UpdatePlaylist(It.IsAny<NavidromeCredentials>(), "pl-1", null, new[] { "s-1", "s-2" }, It.IsAny<int[]>())).ReturnsAsync(true);

            // Act
            var result = await _playlistEditService.AddSongsToPlaylist(new AddSongsToPlaylistRequest { PlaylistId = "pl-1", SongIds = ["s-1", "s-2"] });

            // Assert
            Assert.That(result.Success, Is.True);
        }

        [Test]
        public async Task AddSongsToPlaylist_WithNoSongs_ShouldReturnBadRequest()
        {
            // Act
            var result = await _playlistEditService.AddSongsToPlaylist(new AddSongsToPlaylistRequest { PlaylistId = "pl-1" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Pick at least one song to add"));
        }

        [Test]
        public async Task AddSongsToPlaylist_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playlistEditService.AddSongsToPlaylist(new AddSongsToPlaylistRequest { PlaylistId = "missing", SongIds = ["s-1"] });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }

        [Test]
        public async Task RemoveSongFromPlaylist_ShouldRemoveByIndex()
        {
            // Arrange
            SetUpPlaylist("s-1", "s-2");

            // Act
            var result = await _playlistEditService.RemoveSongFromPlaylist(new RemoveSongFromPlaylistRequest { PlaylistId = "pl-1", SongIndex = 1 });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.UpdatePlaylist(It.IsAny<NavidromeCredentials>(), "pl-1", null, It.Is<string[]>(a => a.Length == 0), new[] { 1 }), Times.Once);
        }

        [Test]
        public async Task RemoveSongFromPlaylist_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playlistEditService.RemoveSongFromPlaylist(new RemoveSongFromPlaylistRequest { PlaylistId = "missing", SongIndex = 0 });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }

        [TestCase(-1)]
        [TestCase(2)]
        public async Task RemoveSongFromPlaylist_WhenIndexOutOfRange_ShouldReturnBadRequest(int songIndex)
        {
            // Arrange
            SetUpPlaylist("s-1", "s-2");

            // Act
            var result = await _playlistEditService.RemoveSongFromPlaylist(new RemoveSongFromPlaylistRequest { PlaylistId = "pl-1", SongIndex = songIndex });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("That song isn't in the playlist any more"));
        }

        [Test]
        public async Task ReorderPlaylist_WithSameSongs_ShouldReplaceInNewOrder()
        {
            // Arrange
            SetUpPlaylist("s-1", "s-2", "s-3");

            // Act
            var result = await _playlistEditService.ReorderPlaylist(new ReorderPlaylistRequest { PlaylistId = "pl-1", SongIds = ["s-3", "s-1", "s-2"] });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.ReplacePlaylistSongs(It.IsAny<NavidromeCredentials>(), "pl-1", new[] { "s-3", "s-1", "s-2" }), Times.Once);
        }

        [Test]
        public async Task ReorderPlaylist_WhenSongsChanged_ShouldReturnConflict()
        {
            // Arrange
            SetUpPlaylist("s-1", "s-2", "s-3");

            // Act
            var result = await _playlistEditService.ReorderPlaylist(new ReorderPlaylistRequest { PlaylistId = "pl-1", SongIds = ["s-2", "s-1"] });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Conflict));
            Assert.That(result.Error, Is.EqualTo("The playlist changed while you were editing it. Reload and try again"));
            _navidromeClient.Verify(x => x.ReplacePlaylistSongs(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<string[]>()), Times.Never);
        }

        [Test]
        public async Task ReorderPlaylist_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playlistEditService.ReorderPlaylist(new ReorderPlaylistRequest { PlaylistId = "missing", SongIds = ["s-1"] });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }
    }
}
