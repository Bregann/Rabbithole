using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Player
{
    [TestFixture]
    public class PlayerScrobbleServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private PlayerScrobbleService _playerScrobbleService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _playerScrobbleService = new PlayerScrobbleService(DbContext, _navidromeClient.Object, MockFactory.CreateCurrentUserHelper(_userId).Object);
        }

        private void SetUpPlaylist(string playlistId)
        {
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), playlistId)).ReturnsAsync(new NavidromePlaylist { Id = playlistId, Name = "Chill" });
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task Scrobble_WhenSongExists_ShouldPassItToNavidrome(bool submission)
        {
            // Arrange
            _navidromeClient.Setup(x => x.Scrobble(It.IsAny<NavidromeCredentials>(), "s-1", submission)).ReturnsAsync(true);

            // Act
            var result = await _playerScrobbleService.Scrobble(new ScrobbleRequest { SongId = "s-1", Submission = submission });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.Scrobble(It.IsAny<NavidromeCredentials>(), "s-1", submission), Times.Once);
        }

        [Test]
        public async Task Scrobble_WhenListenedTo_ShouldAddItToTheListenHistory()
        {
            // Arrange
            _navidromeClient.Setup(x => x.Scrobble(It.IsAny<NavidromeCredentials>(), "s-1", true)).ReturnsAsync(true);
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1")).ReturnsAsync(new NavidromeSong
            {
                Id = "s-1",
                Title = "Harbour Lights",
                Artist = "The Lowlands",
                ArtistId = "ar-1",
                Album = "Paper Moons",
                AlbumId = "al-1",
                Duration = 214,
                MusicBrainzId = "0b2bd1a5-9c4b-4b8e-8a64-9c41d4f7d1a2"
            });

            // Act
            var result = await _playerScrobbleService.Scrobble(new ScrobbleRequest { SongId = "s-1", Submission = true });

            // Assert
            Assert.That(result.Success, Is.True);
            var listen = await DbContext.Listens.SingleAsync();
            Assert.That(listen.UserId, Is.EqualTo(_userId));
            Assert.That(listen.Source, Is.EqualTo(ListenSource.Rabbithole));
            Assert.That(listen.Title, Is.EqualTo("Harbour Lights"));
            Assert.That(listen.ArtistName, Is.EqualTo("The Lowlands"));
            Assert.That(listen.AlbumName, Is.EqualTo("Paper Moons"));
            Assert.That(listen.DurationSeconds, Is.EqualTo(214));
            Assert.That(listen.SongId, Is.EqualTo("s-1"));
            Assert.That(listen.AlbumId, Is.EqualTo("al-1"));
            Assert.That(listen.ArtistId, Is.EqualTo("ar-1"));
            Assert.That(listen.RecordingMbid, Is.EqualTo("0b2bd1a5-9c4b-4b8e-8a64-9c41d4f7d1a2"));
            Assert.That(listen.ListenedAt, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
        }

        [Test]
        public async Task Scrobble_WhenOnlyNowPlaying_ShouldNotAddToTheListenHistory()
        {
            // Arrange
            _navidromeClient.Setup(x => x.Scrobble(It.IsAny<NavidromeCredentials>(), "s-1", false)).ReturnsAsync(true);

            // Act
            await _playerScrobbleService.Scrobble(new ScrobbleRequest { SongId = "s-1", Submission = false });

            // Assert
            Assert.That(await DbContext.Listens.CountAsync(), Is.Zero);
            _navidromeClient.Verify(x => x.GetSong(It.IsAny<NavidromeCredentials>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task Scrobble_WhenNavidromeCantFindTheSongsDetails_ShouldStillSucceedWithoutAListen()
        {
            // Arrange
            _navidromeClient.Setup(x => x.Scrobble(It.IsAny<NavidromeCredentials>(), "s-1", true)).ReturnsAsync(true);

            // Act
            var result = await _playerScrobbleService.Scrobble(new ScrobbleRequest { SongId = "s-1", Submission = true });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await DbContext.Listens.CountAsync(), Is.Zero);
        }

        [Test]
        public async Task Scrobble_WhenSongMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playerScrobbleService.Scrobble(new ScrobbleRequest { SongId = "missing", Submission = true });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Song not found"));
        }

        [Test]
        public async Task RecordPlaylistPlay_FirstPlay_ShouldAddARow()
        {
            // Arrange
            SetUpPlaylist("pl-1");

            // Act
            var result = await _playerScrobbleService.RecordPlaylistPlay(new RecordPlaylistPlayRequest { PlaylistId = "pl-1" });

            // Assert
            Assert.That(result.Success, Is.True);
            var play = await DbContext.PlaylistPlays.SingleAsync();
            Assert.That(play.UserId, Is.EqualTo(_userId));
            Assert.That(play.PlaylistId, Is.EqualTo("pl-1"));
            Assert.That(play.PlayedAt, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
        }

        [Test]
        public async Task RecordPlaylistPlay_PlayedBefore_ShouldUpdateTheExistingRow()
        {
            // Arrange
            SetUpPlaylist("pl-1");
            await TestDatabaseSeedHelper.SeedPlaylistPlay(DbContext, _userId, "pl-1", DateTime.UtcNow.AddDays(-3));

            // Act
            var result = await _playerScrobbleService.RecordPlaylistPlay(new RecordPlaylistPlayRequest { PlaylistId = "pl-1" });

            // Assert
            Assert.That(result.Success, Is.True);
            DbContext.ChangeTracker.Clear();
            var play = await DbContext.PlaylistPlays.SingleAsync();
            Assert.That(play.PlayedAt, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
        }

        [Test]
        public async Task RecordPlaylistPlay_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Act
            var result = await _playerScrobbleService.RecordPlaylistPlay(new RecordPlaylistPlayRequest { PlaylistId = "missing" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
            Assert.That(await DbContext.PlaylistPlays.AnyAsync(), Is.False);
        }

        [Test]
        public async Task Scrobble_ForAnEpisode_ShouldSucceedWithoutTellingNavidrome()
        {
            // Act
            var result = await _playerScrobbleService.Scrobble(new ScrobbleRequest { SongId = "episode-4", Submission = true });

            // Assert
            Assert.That(result.Success, Is.True);
            _navidromeClient.Verify(x => x.Scrobble(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
        }
    }
}
