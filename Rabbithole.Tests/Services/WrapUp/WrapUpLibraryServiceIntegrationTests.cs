using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Domain.Services.WrapUp;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.WrapUp
{
    [TestFixture]
    public class WrapUpLibraryServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private WrapUpLibraryService _wrapUpLibraryService = null!;

        protected override async Task CustomSetUp()
        {
            await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _navidromeClient = MockFactory.CreateNavidromeClient();
            var currentUserHelper = MockFactory.CreateCurrentUserHelper();
            _wrapUpLibraryService = new WrapUpLibraryService(_navidromeClient.Object, new LibraryMatchService(_navidromeClient.Object, currentUserHelper.Object), currentUserHelper.Object);
        }

        private static NavidromeSong Song(string id, string title, string artist = "The Lowlands") => new()
        {
            Id = id,
            Title = title,
            Artist = artist,
            Album = "Paper Moons",
            AlbumId = "al-1",
            Duration = 200
        };

        private static WrapUpSongGroup SongGroup(string title, string artist = "The Lowlands", string? songId = null) => new()
        {
            Title = title,
            ArtistName = artist,
            ListenCount = 1,
            Seconds = 200,
            SongId = songId
        };

        [Test]
        public async Task FindSongs_ShouldUseTheKeptIdThenMatchByName()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), "s-1")).ReturnsAsync(Song("s-1", "Harbour Lights"));
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 0, 0, 20))
                .ReturnsAsync(new NavidromeSearchResult { Song = [Song("s-2", "Paper Cranes"), Song("s-3", "Driftwood")] });

            // Act
            var songs = await _wrapUpLibraryService.FindSongs([
                SongGroup("Harbour Lights", songId: "s-1"),
                SongGroup("Driftwood", songId: "removed"),
                SongGroup("Paper Cranes"),
                SongGroup("Not In The Library")]);

            // Assert
            Assert.That(songs.Select(x => x?.Id), Is.EqualTo(new[] { "s-1", "s-3", "s-2", null }));
            Assert.That(songs[0]!.Title, Is.EqualTo("Harbour Lights"));
        }

        [Test]
        public async Task FindAlbums_ShouldUseTheKeptIdThenSearchByNameAndArtist()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetAlbum(It.IsAny<NavidromeCredentials>(), "al-1")).ReturnsAsync(new NavidromeAlbum { Id = "al-1", Name = "Paper Moons", Artist = "The Lowlands", SongCount = 8 });
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 0, 10, 0))
                .ReturnsAsync(new NavidromeSearchResult
                {
                    Album =
                    [
                        new NavidromeAlbum { Id = "al-9", Name = "Glass Harbour", Artist = "Someone Else" },
                        new NavidromeAlbum { Id = "al-7", Name = "Glass Harbour (Remastered)", Artist = "Ada Wren", SongCount = 6 }
                    ]
                });

            // Act
            var albums = await _wrapUpLibraryService.FindAlbums([
                new WrapUpAlbumGroup { Name = "Paper Moons", ArtistName = "The Lowlands", ListenCount = 3, Seconds = 600, AlbumId = "al-1" },
                new WrapUpAlbumGroup { Name = "Glass Harbour", ArtistName = "Ada Wren", ListenCount = 2, Seconds = 400 },
                new WrapUpAlbumGroup { Name = "Glass Harbour", ArtistName = "Nobody We Have", ListenCount = 1, Seconds = 200 }]);

            // Assert
            Assert.That(albums.Select(x => x?.Id), Is.EqualTo(new[] { "al-1", "al-7", null }));
            Assert.That(albums[1]!.SongCount, Is.EqualTo(6));
        }

        [Test]
        public async Task FindArtists_ShouldUseTheKeptIdThenSearchByName()
        {
            // Arrange
            _navidromeClient.Setup(x => x.GetArtist(It.IsAny<NavidromeCredentials>(), "ar-1")).ReturnsAsync(new NavidromeArtist { Id = "ar-1", Name = "The Lowlands", AlbumCount = 1 });
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 10, 0, 0))
                .ReturnsAsync(new NavidromeSearchResult { Artist = [new NavidromeArtist { Id = "ar-2", Name = "Ada Wren", AlbumCount = 2, CoverArt = "ar-2" }] });

            // Act
            var artists = await _wrapUpLibraryService.FindArtists([
                new WrapUpArtistGroup { Name = "Lowlands", ListenCount = 3, Seconds = 600, ArtistId = "ar-1" },
                new WrapUpArtistGroup { Name = "ada wren", ListenCount = 2, Seconds = 400 },
                new WrapUpArtistGroup { Name = "Unknown Artist", ListenCount = 1, Seconds = 200 }]);

            // Assert
            Assert.That(artists.Select(x => x?.Id), Is.EqualTo(new[] { "ar-1", "ar-2", null }));
            Assert.That(artists[1]!.CoverArtId, Is.EqualTo("ar-2"));
        }

        [Test]
        public async Task FindSongs_WhenGivenNothing_ShouldReturnEmpty()
        {
            // Act
            var songs = await _wrapUpLibraryService.FindSongs([]);

            // Assert
            Assert.That(songs, Is.Empty);
        }
    }
}
