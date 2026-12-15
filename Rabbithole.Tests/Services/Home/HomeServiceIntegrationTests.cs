using Microsoft.Extensions.Caching.Memory;
using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Services.Feedback;
using Rabbithole.Domain.Services.Home;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Home
{
    [TestFixture]
    public class HomeServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private HomeService _homeService = null!;
        private MemoryCache _memoryCache = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _navidromeClient.Setup(x => x.GetScanStatus(It.IsAny<NavidromeCredentials>())).ReturnsAsync(new NavidromeScanStatus { Count = 120 });
            var currentUserHelper = MockFactory.CreateCurrentUserHelper(_userId).Object;
            _memoryCache = new MemoryCache(new MemoryCacheOptions());
            _homeService = new HomeService(DbContext, _navidromeClient.Object, new BlocklistService(DbContext, currentUserHelper), currentUserHelper, _memoryCache);
        }

        [TearDown]
        public void DisposeCache()
        {
            _memoryCache.Dispose();
        }

        [Test]
        public async Task GetHome_ShouldCountLibraryAndNewAlbums()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromeArtist { Id = "ar-1", Name = "One", AlbumCount = 3 },
                new NavidromeArtist { Id = "ar-2", Name = "Two", AlbumCount = 2 }
            ]);
            _navidromeClient.Setup(x => x.GetAlbumList(It.IsAny<NavidromeCredentials>(), NavidromeAlbumListType.Newest, It.IsAny<int>(), 0)).ReturnsAsync(
            [
                new NavidromeAlbum { Id = "al-new", Name = "New", Created = DateTime.UtcNow.AddDays(-1) },
                new NavidromeAlbum { Id = "al-old", Name = "Old", Created = DateTime.UtcNow.AddDays(-30) }
            ]);

            // Act
            var home = await _homeService.GetHome();

            // Assert
            Assert.That(home.Stats.SongCount, Is.EqualTo(120));
            Assert.That(home.Stats.AlbumCount, Is.EqualTo(5));
            Assert.That(home.Stats.ArtistCount, Is.EqualTo(2));
            Assert.That(home.Stats.NewThisWeekCount, Is.EqualTo(1));
            Assert.That(home.RecentlyAdded.Select(x => x.Id), Is.EqualTo(new[] { "al-new", "al-old" }));
        }

        [Test]
        public async Task GetHome_WhenSongCountIsUnchanged_ShouldReuseTheAlbumAndArtistCounts()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromeArtist { Id = "ar-1", Name = "One", AlbumCount = 3 }
            ]);

            // Act
            await _homeService.GetHome();
            var home = await _homeService.GetHome();

            // Assert
            _navidromeClient.Verify(x => x.GetArtists(It.IsAny<NavidromeCredentials>()), Times.Once);
            Assert.That(home.Stats.AlbumCount, Is.EqualTo(3));
            Assert.That(home.Stats.ArtistCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GetHome_WhenSongCountChanges_ShouldCountAlbumsAndArtistsAgain()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromeArtist { Id = "ar-1", Name = "One", AlbumCount = 3 }
            ]);
            await _homeService.GetHome();

            // A scan added an artist's album
            _navidromeClient.Setup(x => x.GetScanStatus(It.IsAny<NavidromeCredentials>())).ReturnsAsync(new NavidromeScanStatus { Count = 130 });
            _navidromeClient.Setup(x => x.GetArtists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromeArtist { Id = "ar-1", Name = "One", AlbumCount = 3 },
                new NavidromeArtist { Id = "ar-2", Name = "Two", AlbumCount = 1 }
            ]);

            // Act
            var home = await _homeService.GetHome();

            // Assert
            _navidromeClient.Verify(x => x.GetArtists(It.IsAny<NavidromeCredentials>()), Times.Exactly(2));
            Assert.That(home.Stats.SongCount, Is.EqualTo(130));
            Assert.That(home.Stats.AlbumCount, Is.EqualTo(4));
            Assert.That(home.Stats.ArtistCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GetHome_WhenManyAlbumsAreNew_ShouldReturnTwentyRecentlyAdded()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbumList(It.IsAny<NavidromeCredentials>(), NavidromeAlbumListType.Newest, It.IsAny<int>(), 0)).ReturnsAsync(
                [.. Enumerable.Range(1, 30).Select(i => new NavidromeAlbum { Id = $"al-{i}", Name = $"Album {i}", Created = DateTime.UtcNow.AddDays(-i) })]);

            // Act
            var home = await _homeService.GetHome();

            // Assert
            Assert.That(home.RecentlyAdded, Has.Length.EqualTo(20));
            Assert.That(home.RecentlyAdded[0].Id, Is.EqualTo("al-1"));
        }

        [Test]
        public async Task GetHome_ShouldListWhatWasPlayedNewestFirst()
        {
            // Arrange
            var now = DateTime.UtcNow;
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Album, "al-1", "Played yesterday", now.AddDays(-1));
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Radio, "song:s-1", "Sometimes radio", now);
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Artist, "ar-1", "Ada", now.AddHours(-1));

            // Act
            var home = await _homeService.GetHome();

            // Assert
            Assert.That(home.RecentlyPlayed.Select(x => x.Id), Is.EqualTo(new[] { "song:s-1", "ar-1", "al-1" }));
            Assert.That(home.RecentlyPlayed.Select(x => x.Kind), Is.EqualTo(new[] { RecentlyPlayedKind.Radio, RecentlyPlayedKind.Artist, RecentlyPlayedKind.Album }));
            Assert.That(home.RecentlyPlayed[0].Name, Is.EqualTo("Sometimes radio"));
        }

        [Test]
        public async Task GetHome_ShouldNotListAlbumsNavidromeSaysWerePlayed()
        {
            // Arrange: a radio scrobbles songs from albums the user never chose
            _navidromeClient.Setup(x => x.GetAlbumList(It.IsAny<NavidromeCredentials>(), NavidromeAlbumListType.Recent, It.IsAny<int>(), 0)).ReturnsAsync(
            [
                new NavidromeAlbum { Id = "al-1", Name = "From the radio", Artist = "A", Played = DateTime.UtcNow }
            ]);

            // Act
            var home = await _homeService.GetHome();

            // Assert
            Assert.That(home.RecentlyPlayed, Is.Empty);
        }

        [Test]
        public async Task GetHome_ShouldOnlyListTheSignedInUsersPlays()
        {
            // Arrange
            var other = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "other");
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, other.Id, RecentlyPlayedKind.Album, "al-1", "Theirs", DateTime.UtcNow);

            // Act
            var home = await _homeService.GetHome();

            // Assert
            Assert.That(home.RecentlyPlayed, Is.Empty);
        }

        [Test]
        public async Task GetHome_ShouldShowPlaylistsAsTheyAreNow()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Playlist, "pl-1", "Old name", DateTime.UtcNow);
            _navidromeClient.Setup(x => x.GetPlaylists(It.IsAny<NavidromeCredentials>())).ReturnsAsync(
            [
                new NavidromePlaylist { Id = "pl-1", Name = "Late Night Drives", SongCount = 8, CoverArt = "pl-1-cover" }
            ]);

            // Act
            var home = await _homeService.GetHome();

            // Assert
            var playlist = home.RecentlyPlayed.Single();
            Assert.That(playlist.Name, Is.EqualTo("Late Night Drives"));
            Assert.That(playlist.Meta, Is.EqualTo("8"));
            Assert.That(playlist.CoverArtId, Is.EqualTo("pl-1-cover"));
        }

        [Test]
        public async Task GetHome_ShouldLeaveOutPlaylistsThatNoLongerExist()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Playlist, "pl-deleted", "Gone", DateTime.UtcNow);

            // Act
            var home = await _homeService.GetHome();

            // Assert
            Assert.That(home.RecentlyPlayed, Is.Empty);
        }

        [Test]
        public async Task GetHome_ShouldIncludeTheSongForASongPlayedOnItsOwn()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Song, "s-1", "Sometimes", DateTime.UtcNow);
            await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Song, "s-gone", "Removed", DateTime.UtcNow.AddMinutes(-1));
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1")).ReturnsAsync(new NavidromeSong { Id = "s-1", Title = "Sometimes", Artist = "Ada" });

            // Act
            var home = await _homeService.GetHome();

            // Assert
            var song = home.RecentlyPlayed.Single();
            Assert.That(song.Kind, Is.EqualTo(RecentlyPlayedKind.Song));
            Assert.That(song.Song?.Id, Is.EqualTo("s-1"));
            Assert.That(song.Song?.ArtistName, Is.EqualTo("Ada"));
        }

        [Test]
        public async Task GetHome_ShouldShowAtMostTwentyRecentlyPlayed()
        {
            // Arrange
            for (var i = 0; i < 25; i++)
            {
                await TestDatabaseSeedHelper.SeedRecentPlay(DbContext, _userId, RecentlyPlayedKind.Album, $"al-{i}", $"Album {i}", DateTime.UtcNow.AddMinutes(-i));
            }

            // Act
            var home = await _homeService.GetHome();

            // Assert
            Assert.That(home.RecentlyPlayed, Has.Length.EqualTo(20));
            Assert.That(home.RecentlyPlayed[0].Id, Is.EqualTo("al-0"));
        }

        [Test]
        public async Task GetHome_ShouldRankOnRepeatByPlayCount()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbumList(It.IsAny<NavidromeCredentials>(), NavidromeAlbumListType.Frequent, It.IsAny<int>(), 0)).ReturnsAsync(
            [
                new NavidromeAlbum { Id = "al-1", Name = "Frequent" }
            ]);
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-1")).ReturnsAsync(new NavidromeAlbum
            {
                Id = "al-1",
                Name = "Frequent",
                Song =
                [
                    new NavidromeSong { Id = "s-1", Title = "Sometimes", PlayCount = 3 },
                    new NavidromeSong { Id = "s-2", Title = "Never", PlayCount = 0 },
                    new NavidromeSong { Id = "s-3", Title = "Always", PlayCount = 40 }
                ]
            });

            // Act
            var home = await _homeService.GetHome();

            // Assert
            Assert.That(home.OnRepeat.Select(x => x.Id), Is.EqualTo(new[] { "s-3", "s-1" }));
        }

        [Test]
        public async Task GetShuffle_FromLiked_ShouldOnlyUseStarredSongs()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetStarred(It.IsAny<NavidromeCredentials>())).ReturnsAsync(new NavidromeSearchResult
            {
                Song = [new NavidromeSong { Id = "liked-1", Title = "One" }, new NavidromeSong { Id = "liked-2", Title = "Two" }]
            });

            // Act
            var shuffle = await _homeService.GetShuffle(ShuffleSource.Liked);

            // Assert
            Assert.That(shuffle.Songs.Select(x => x.Id), Is.EquivalentTo(new[] { "liked-1", "liked-2" }));
            _navidromeClient.Verify(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetShuffle_FromLibrary_ShouldUseRandomSongs()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 100)).ReturnsAsync([new NavidromeSong { Id = "random-1", Title = "Random" }]);

            // Act
            var shuffle = await _homeService.GetShuffle(ShuffleSource.Library);

            // Assert
            Assert.That(shuffle.Songs.Single().Id, Is.EqualTo("random-1"));
        }

        [Test]
        public async Task GetShuffle_FromLibrary_ShouldLeaveOutSongsAndArtistsMarkedNotForMe()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Song, "other-copy", "Copper Wire", "The Hollow Sound");
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Artist, "ar-2", "Ada Wren");
            _navidromeClient.Setup(x => x.GetRandomSongs(It.IsAny<NavidromeCredentials>(), 100)).ReturnsAsync(
            [
                new NavidromeSong { Id = "s-1", Title = "Copper Wire (2024 Remaster)", Artist = "The Hollow Sound" },
                new NavidromeSong { Id = "s-2", Title = "Sea Glass", Artist = "Ada Wren", ArtistId = "ar-2" },
                new NavidromeSong { Id = "s-3", Title = "Tidewater", Artist = "Ada Wren & Kestrel" },
                new NavidromeSong { Id = "s-4", Title = "Keeper", Artist = "Juno Grey" }
            ]);

            // Act
            var shuffle = await _homeService.GetShuffle(ShuffleSource.Library);

            // Assert
            Assert.That(shuffle.Songs.Select(x => x.Id), Is.EqualTo(new[] { "s-4" }));
        }

        [Test]
        public async Task GetShuffle_FromLiked_ShouldKeepLikedSongsMarkedNotForMe()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedBlockedItem(DbContext, _userId, BlockedItemKind.Song, "liked-1", "One");
            _navidromeClient.Setup(x => x.GetStarred(It.IsAny<NavidromeCredentials>())).ReturnsAsync(new NavidromeSearchResult
            {
                Song = [new NavidromeSong { Id = "liked-1", Title = "One" }]
            });

            // Act
            var shuffle = await _homeService.GetShuffle(ShuffleSource.Liked);

            // Assert
            Assert.That(shuffle.Songs.Single().Id, Is.EqualTo("liked-1"));
        }
    }
}
