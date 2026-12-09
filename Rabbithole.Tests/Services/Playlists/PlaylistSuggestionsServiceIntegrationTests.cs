using Moq;
using Rabbithole.Domain.DTOs.AudioMuse;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.AudioMuse;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Playlists;
using Rabbithole.Domain.Services.Radio;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Playlists
{
    [TestFixture]
    public class PlaylistSuggestionsServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private const string PlaylistId = "pl-1";

        private Mock<IAudioMuseClient> _audioMuseClient = null!;
        private Mock<INavidromeClient> _navidromeClient = null!;
        private PlaylistSuggestionsService _playlistSuggestionsService = null!;
        private Dictionary<string, NavidromeSong> _library = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _audioMuseClient = MockFactory.CreateAudioMuseClient();
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _library = [];

            _navidromeClient
                .Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), It.IsAny<string>()))
                .ReturnsAsync((NavidromeCredentials _, string id) => _library.GetValueOrDefault(id) ?? Song(id));

            var currentUserHelper = MockFactory.CreateCurrentUserHelper().Object;
            var similarSongsService = new SimilarSongsService(_audioMuseClient.Object, _navidromeClient.Object, currentUserHelper);
            _playlistSuggestionsService = new PlaylistSuggestionsService(_navidromeClient.Object, similarSongsService, currentUserHelper);
        }

        private static NavidromeSong Song(string id, string? title = null, string artist = "Artist") => new() { Id = id, Title = title ?? $"Song {id}", Artist = artist };

        private void SetUpPlaylist(params NavidromeSong[] songs)
        {
            _navidromeClient
                .Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), PlaylistId))
                .ReturnsAsync(new NavidromePlaylist { Id = PlaylistId, Name = "Mix", Entry = songs });
        }

        private void SetUpAudioMuse(string songId, params string[] similarIds)
        {
            _audioMuseClient
                .Setup(x => x.GetSimilarTracks(songId, It.IsAny<int>()))
                .ReturnsAsync([.. similarIds.Select(id => new AudioMuseSimilarTrack { ItemId = id })]);
        }

        [Test]
        public async Task GetPlaylistSuggestions_ShouldRankSongsSeveralSeedsAgreeOnFirstAndLeaveOutThePlaylistsSongs()
        {
            // Arrange
            SetUpPlaylist(Song("a"), Song("b"));
            SetUpAudioMuse("a", "x", "y", "b");
            SetUpAudioMuse("b", "y", "z");

            // Act
            var result = await _playlistSuggestionsService.GetPlaylistSuggestions(PlaylistId);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "y", "x", "z" }));
        }

        [Test]
        public async Task GetPlaylistSuggestions_ShouldLeaveOutAnotherCopyOfASongInThePlaylist()
        {
            // Arrange
            SetUpPlaylist(Song("a", "Sea Glass", "Ada Wren"));
            _library["a-live"] = Song("a-live", "Sea Glass", "Ada Wren");
            SetUpAudioMuse("a", "a-live", "x");

            // Act
            var result = await _playlistSuggestionsService.GetPlaylistSuggestions(PlaylistId);

            // Assert
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "x" }));
        }

        [Test]
        public async Task GetPlaylistSuggestions_ForALongPlaylist_ShouldSeedFromSongsSpreadThroughIt()
        {
            // Arrange
            SetUpPlaylist([.. Enumerable.Range(0, 12).Select(i => Song($"s{i}"))]);

            // Act
            await _playlistSuggestionsService.GetPlaylistSuggestions(PlaylistId);

            // Assert
            foreach (var seed in new[] { "s0", "s2", "s4", "s6", "s8", "s10" })
            {
                _audioMuseClient.Verify(x => x.GetSimilarTracks(seed, It.IsAny<int>()), Times.Once);
            }

            _audioMuseClient.Verify(x => x.GetSimilarTracks(It.IsAny<string>(), It.IsAny<int>()), Times.Exactly(6));
        }

        [Test]
        public async Task GetPlaylistSuggestions_WhenTheSameSongComesUpTwiceUnderDifferentIds_ShouldKeepOne()
        {
            // Arrange
            SetUpPlaylist(Song("a"));
            _library["x1"] = Song("x1", "Low Tide", "The Lowlands");
            _library["x2"] = Song("x2", "Low Tide", "The Lowlands");
            SetUpAudioMuse("a", "x1", "x2", "y");

            // Act
            var result = await _playlistSuggestionsService.GetPlaylistSuggestions(PlaylistId);

            // Assert
            Assert.That(result.Value.Songs.Select(x => x.Id), Is.EqualTo(new[] { "x1", "y" }));
        }

        [Test]
        public async Task GetPlaylistSuggestions_ForAnEmptyPlaylist_ShouldSuggestNothing()
        {
            // Arrange
            SetUpPlaylist();

            // Act
            var result = await _playlistSuggestionsService.GetPlaylistSuggestions(PlaylistId);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Songs, Is.Empty);
            _audioMuseClient.Verify(x => x.GetSimilarTracks(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetPlaylistSuggestions_WhenPlaylistMissing_ShouldReturnNotFound()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetPlaylist(It.IsAny<NavidromeCredentials>(), "missing")).ReturnsAsync((NavidromePlaylist?)null);

            // Act
            var result = await _playlistSuggestionsService.GetPlaylistSuggestions("missing");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("Playlist not found"));
        }
    }
}
