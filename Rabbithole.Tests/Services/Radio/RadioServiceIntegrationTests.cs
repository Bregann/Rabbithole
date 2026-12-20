using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.AudioMuse;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.AudioMuse;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Domain.Services.Radio;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Radio
{
    [TestFixture]
    public class RadioServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const string NothingSimilar = "Couldn't find any similar songs in your library";

        private Mock<IAudioMuseClient> _audioMuseClient = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private RadioService _radioService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _audioMuseClient = MockFactory.CreateAudioMuseClient();
            _navidromeClient = MockFactory.CreateNavidromeClient();

            // Every song id is in the library
            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), It.IsAny<string>()))
                .ReturnsAsync((NavidromeCredentials _, string id) => Song(id));

            var currentUserHelper = MockFactory.CreateCurrentUserHelper().Object;
            var similarSongsService = new SimilarSongsService(_audioMuseClient.Object, _navidromeClient.Object, currentUserHelper);
            _radioService = new RadioService(_navidromeClient.Object, similarSongsService, new RadioSongFilterService(DbContext, new BlocklistService(DbContext, currentUserHelper), currentUserHelper), currentUserHelper);
        }

        private static NavidromeSong Song(string id, int playCount = 0, int track = 1) =>
            new() { Id = id, Title = $"Song {id}", Artist = "Artist", PlayCount = playCount, Track = track, DiscNumber = 1 };

        private void SetUpAudioMuse(string songId, params string[] similarIds)
        {
            _audioMuseClient
                .Setup(x => x.GetSimilarTracks(songId, It.IsAny<int>()))
                .ReturnsAsync([.. similarIds.Select(id => new AudioMuseSimilarTrack { ItemId = id })]);
        }

        private void SetUpAlbum(string albumId, string name, params NavidromeSong[] songs)
        {
            _navidromeClient
                .Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), albumId))
                .ReturnsAsync(new NavidromeAlbum { Id = albumId, Name = name, Song = songs });
        }

        [Test]
        public async Task GetSongRadio_ShouldStartWithTheSongThenItsSimilarSongs()
        {
            // Arrange
            SetUpAudioMuse("s-1", "s-4", "s-2", "s-3");

            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Song s-1 radio"));
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1", "s-4", "s-2", "s-3" }));
            Assert.That(result.Value.Songs[1].Title, Is.EqualTo("Song s-4"));
            _audioMuseClient.Verify(x => x.GetSimilarTracks("s-1", 50), Times.Once);
        }

        [Test]
        public async Task GetSongRadio_ShouldLeaveOutSongsMarkedNotForMe()
        {
            // Arrange
            SetUpAudioMuse("s-1", "s-2", "s-3", "s-4");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, 1, BlockedItemKind.Song, "s-3", "Song s-3", "Artist");

            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1", "s-2", "s-4" }));
        }

        private void SetUpSong(string id, string title, string? album = null)
        {
            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), id))
                .ReturnsAsync(new NavidromeSong { Id = id, Title = title, Album = album, Artist = "Artist" });
        }

        private Task SkipLiveSongs()
        {
            return DbContext.Users.ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RadioSkipsLiveSongs, true));
        }

        [Test]
        public async Task GetSongRadio_WhenSkippingLiveSongs_ShouldLeaveOutLiveRecordings()
        {
            // Arrange
            await SkipLiveSongs();
            SetUpSong("s-2", "Song s-2 (Live)");
            SetUpSong("s-3", "Song s-3", "Live at Leeds");
            SetUpAudioMuse("s-1", "s-2", "s-3", "s-4");

            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1", "s-4" }));
        }

        [Test]
        public async Task GetSongRadio_WhenNotSkippingLiveSongs_ShouldKeepLiveRecordings()
        {
            // Arrange
            SetUpSong("s-2", "Song s-2 (Live)");
            SetUpAudioMuse("s-1", "s-2", "s-3");

            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1", "s-2", "s-3" }));
        }

        [Test]
        public async Task GetSongRadio_WhenSkippingLiveSongsAndStartingFromOne_ShouldStillPlayIt()
        {
            // Arrange
            await SkipLiveSongs();
            SetUpSong("s-1", "Song s-1 (Live)");
            SetUpAudioMuse("s-1", "s-2");

            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1", "s-2" }));
        }

        [Test]
        public async Task GetSongRadio_WhenSkippingLiveSongsAndEverySimilarSongIsLive_ShouldReturnNotFound()
        {
            // Arrange
            await SkipLiveSongs();
            SetUpSong("s-2", "Song s-2 - Live");
            SetUpAudioMuse("s-1", "s-2");

            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo(NothingSimilar));
        }

        [Test]
        public async Task GetAlbumRadio_WhenSkippingLiveSongs_ShouldNotStartFromALiveSong()
        {
            // Arrange
            await SkipLiveSongs();
            SetUpAlbum("al-1", "Album",
                new NavidromeSong { Id = "s-1", Title = "Song s-1 (Live)", Artist = "Artist", PlayCount = 50, Track = 1, DiscNumber = 1 },
                Song("s-2", playCount: 10, track: 2));
            SetUpAudioMuse("s-2", "s-3");

            // Act
            var result = await _radioService.GetAlbumRadio("al-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs[0].Id, Is.EqualTo("s-2"));
            Assert.That(result.Value.Songs.Select(x => x.Id), Does.Not.Contain("s-1"));
        }

        [Test]
        public async Task GetSongRadio_WhenEverySimilarSongIsNotForMe_ShouldReturnNotFound()
        {
            // Arrange
            SetUpAudioMuse("s-1", "s-2");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, 1, BlockedItemKind.Song, "s-2", "Song s-2", "Artist");

            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo(NothingSimilar));
        }

        [Test]
        public async Task GetSongRadio_ShouldStopAfterFiftySimilarSongs()
        {
            // Arrange
            SetUpAudioMuse("s-1", [.. Enumerable.Range(2, 70).Select(x => $"s-{x}")]);

            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Value.Songs, Has.Length.EqualTo(51));
        }

        [Test]
        public async Task GetSongRadio_ShouldAvoidTheSameArtistTwiceInARow()
        {
            // Arrange
            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), It.IsAny<string>()))
                .ReturnsAsync((NavidromeCredentials _, string id) => new NavidromeSong { Id = id, Title = id, Artist = id.Split('-')[0] });
            SetUpAudioMuse("ada-1", "ada-2", "ada-3", "pike-1", "ada-4", "pines-1", "pines-2");

            // Act
            var result = await _radioService.GetSongRadio("ada-1");

            // Assert
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "ada-1", "pike-1", "ada-2", "pines-1", "ada-3", "pines-2", "ada-4" }));
        }

        [Test]
        public async Task GetSongRadio_WhenSongMissing_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "missing")).ReturnsAsync((NavidromeSong?)null);

            // Act
            var result = await _radioService.GetSongRadio("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Song not found"));
        }

        [Test]
        public async Task GetSongRadio_WhenNothingIsSimilar_ShouldReturnNotFound()
        {
            // Act
            var result = await _radioService.GetSongRadio("s-1");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo(NothingSimilar));
        }

        [Test]
        public async Task GetAlbumRadio_ShouldStartFromTheMostPlayedSongsAndLetTheirSimilarSongsTakeTurns()
        {
            // Arrange
            SetUpAlbum("al-1", "Paper Moons", Song("t-1", 2, 1), Song("t-2", 9, 2), Song("t-3", 0, 3), Song("t-4", 5, 4));
            SetUpAudioMuse("t-2", "a-1", "shared", "a-2");
            SetUpAudioMuse("t-4", "b-1", "b-2");
            SetUpAudioMuse("t-1", "shared", "t-2", "c-2");

            // Act
            var result = await _radioService.GetAlbumRadio("al-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("Paper Moons radio"));
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "t-2", "a-1", "b-1", "shared", "b-2", "a-2", "c-2" }));
            _audioMuseClient.Verify(x => x.GetSimilarTracks(It.IsAny<string>(), 17), Times.Exactly(3));
            _audioMuseClient.Verify(x => x.GetSimilarTracks("t-3", It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetAlbumRadio_WhenNothingHasBeenPlayed_ShouldStartFromTheFirstSongs()
        {
            // Arrange
            SetUpAlbum("al-1", "Paper Moons", Song("t-3", 0, 3), Song("t-1", 0, 1), Song("t-2", 0, 2), Song("t-4", 0, 4));
            SetUpAudioMuse("t-1", "a-1");

            // Act
            var result = await _radioService.GetAlbumRadio("al-1");

            // Assert
            Assert.That(result.Value.Songs.First().Id, Is.EqualTo("t-1"));
            _audioMuseClient.Verify(x => x.GetSimilarTracks("t-4", It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetAlbumRadio_WhenAlbumMissing_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "missing")).ReturnsAsync((NavidromeAlbum?)null);

            // Act
            var result = await _radioService.GetAlbumRadio("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Album not found"));
        }

        [Test]
        public async Task GetAlbumRadio_WhenAlbumHasNoSongs_ShouldReturnNotFound()
        {
            // Arrange
            SetUpAlbum("al-1", "Empty");

            // Act
            var result = await _radioService.GetAlbumRadio("al-1");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo(NothingSimilar));
        }

        [Test]
        public async Task GetArtistRadio_ShouldStartFromTheMostPlayedSongOfEachOfTheMostPlayedAlbums()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "ar-1")).ReturnsAsync(new NavidromeArtist
            {
                Id = "ar-1",
                Name = "The Lowlands",
                Album =
                [
                    new NavidromeAlbum { Id = "al-1", PlayCount = 4 },
                    new NavidromeAlbum { Id = "al-2", PlayCount = 40 },
                    new NavidromeAlbum { Id = "al-3", PlayCount = 1 },
                    new NavidromeAlbum { Id = "al-4", PlayCount = 12 }
                ]
            });
            SetUpAlbum("al-1", "One", Song("one-1", 1, 1), Song("one-2", 3, 2));
            SetUpAlbum("al-2", "Two", Song("two-1", 20, 1), Song("two-2", 20, 2));
            SetUpAlbum("al-4", "Four", Song("four-1", 0, 1), Song("four-2", 12, 2));
            SetUpAudioMuse("two-1", "x-1");
            SetUpAudioMuse("four-2", "x-2");
            SetUpAudioMuse("one-2", "x-3");

            // Act
            var result = await _radioService.GetArtistRadio("ar-1");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo("The Lowlands radio"));
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "two-1", "x-1", "x-2", "x-3" }));
            _navidromeClient.Verify(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-3"), Times.Never);
        }

        [Test]
        public async Task GetArtistRadio_WhenArtistMissing_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "missing")).ReturnsAsync((NavidromeArtist?)null);

            // Act
            var result = await _radioService.GetArtistRadio("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Artist not found"));
        }

        [Test]
        public async Task GetArtistRadio_WhenArtistHasNoAlbums_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "ar-1")).ReturnsAsync(new NavidromeArtist { Id = "ar-1", Name = "Nobody" });

            // Act
            var result = await _radioService.GetArtistRadio("ar-1");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo(NothingSimilar));
        }

        [Test]
        public async Task GetSongRadio_WhenNavidromeIsUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1"))
                .ThrowsAsync(new ExternalServiceException("Could not reach Navidrome"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _radioService.GetSongRadio("s-1"));
        }
    }
}
