using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Tests.MockNavidrome
{
    [TestFixture]
    public class MockNavidromeClientTests
    {
        private static readonly NavidromeCredentials _credentials = new() { Username = "ben", Password = "anything" };

        private MockNavidromeClient _client = null!;

        [SetUp]
        public void SetUp()
        {
            _client = new MockNavidromeClient();
        }

        [Test]
        public async Task Ping_ShouldAcceptAnyUsernameAndPassword()
        {
            // Act
            var result = await _client.Ping(_credentials);

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public async Task Ping_WithBlankPassword_ShouldReject()
        {
            // Act
            var result = await _client.Ping(new NavidromeCredentials { Username = "ben", Password = "" });

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task StartScan_ShouldBeOverAtOnce()
        {
            // Act
            var started = await _client.StartScan(_credentials);
            var status = await _client.GetScanStatus(_credentials);

            // Assert
            Assert.That(started, Is.True);
            Assert.That(status.Scanning, Is.False);
        }

        [Test]
        public async Task GetSong_ShouldReturnTheSongAndNullForAnUnknownId()
        {
            // Act
            var song = await _client.GetSong(_credentials, "al-1-tr-1");
            var missing = await _client.GetSong(_credentials, "nope");

            // Assert
            Assert.That(song?.Title, Is.EqualTo("Harbour Lights"));
            Assert.That(missing, Is.Null);
        }

        [Test]
        public async Task GetSimilarSongs_ShouldOnlyGiveOtherArtistsAndStayTheSameEachTime()
        {
            // Act
            var first = await _client.GetSimilarSongs(_credentials, "al-1-tr-1", 10);
            var second = await _client.GetSimilarSongs(_credentials, "al-1-tr-1", 10);

            // Assert
            Assert.That(first, Has.Length.EqualTo(10));
            Assert.That(first.Select(x => x.Artist), Has.None.EqualTo("The Lowlands"));
            Assert.That(second.Select(x => x.Id), Is.EqualTo(first.Select(x => x.Id)));
        }

        [Test]
        public async Task GetSimilarSongs_ShouldTakeAlbumAndArtistIdsAndNothingElse()
        {
            // Act
            var forAlbum = await _client.GetSimilarSongs(_credentials, "al-2", 5);
            var forArtist = await _client.GetSimilarSongs(_credentials, "ar-1", 5);
            var forUnknown = await _client.GetSimilarSongs(_credentials, "nope", 5);

            // Assert
            Assert.That(forAlbum.Select(x => x.Artist), Has.None.EqualTo("Marlow Pike"));
            Assert.That(forArtist.Select(x => x.Artist), Has.None.EqualTo("The Lowlands"));
            Assert.That(forUnknown, Is.Empty);
        }

        [Test]
        public async Task Search_ShouldMatchEveryWordAcrossTitleArtistAndAlbum()
        {
            // Act
            var result = await _client.Search(_credentials, "ada wren sea glass", 5, 5, 20);

            // Assert
            Assert.That(result.Song.Select(x => x.Title), Is.EqualTo(new[] { "Sea Glass" }));
            Assert.That(result.Artist, Is.Empty);
        }

        [Test]
        public async Task GetAlbum_ShouldReturnTheAlbumsSongs()
        {
            // Act
            var album = await _client.GetAlbum(_credentials, "al-1");

            // Assert
            Assert.That(album, Is.Not.Null);
            Assert.That(album!.Song, Is.Not.Empty);
            Assert.That(album.Song.All(x => x.AlbumId == "al-1"), Is.True);
        }

        [Test]
        public async Task GetAlbum_WhenMissing_ShouldReturnNull()
        {
            // Act
            var album = await _client.GetAlbum(_credentials, "missing");

            // Assert
            Assert.That(album, Is.Null);
        }

        [Test]
        public async Task SetStarred_ShouldShowUpInStarred()
        {
            // Arrange
            var album = await _client.GetAlbum(_credentials, "al-8");
            var song = album!.Song.First(x => x.Starred == null);

            // Act
            var result = await _client.SetStarred(_credentials, song.Id, true);
            var starred = await _client.GetStarred(_credentials);

            // Assert
            Assert.That(result, Is.True);
            Assert.That(starred.Song.Select(x => x.Id), Does.Contain(song.Id));
        }

        [Test]
        public async Task CreatePlaylist_ThenUpdate_ShouldKeepEditsInMemory()
        {
            // Arrange
            var album = await _client.GetAlbum(_credentials, "al-1");
            var songIds = album!.Song.Take(3).Select(x => x.Id).ToArray();

            // Act
            var created = await _client.CreatePlaylist(_credentials, "Road Trip", songIds);
            await _client.UpdatePlaylist(_credentials, created!.Id, "Renamed", [], [0]);
            var playlist = await _client.GetPlaylist(_credentials, created.Id);

            // Assert
            Assert.That(playlist!.Name, Is.EqualTo("Renamed"));
            Assert.That(playlist.Entry.Select(x => x.Id), Is.EqualTo(songIds[1..]));
        }

        [Test]
        public async Task SavePlayQueue_ShouldBeReturnedForTheSameUserOnly()
        {
            // Arrange
            var album = await _client.GetAlbum(_credentials, "al-1");
            var songIds = album!.Song.Take(2).Select(x => x.Id).ToArray();

            // Act
            await _client.SavePlayQueue(_credentials, songIds, songIds[1], 5_000);
            var queue = await _client.GetPlayQueue(_credentials);
            var someoneElses = await _client.GetPlayQueue(new NavidromeCredentials { Username = "someone-else", Password = "x" });

            // Assert
            Assert.That(queue!.Entry.Select(x => x.Id), Is.EqualTo(songIds));
            Assert.That(queue.Current, Is.EqualTo(songIds[1]));
            Assert.That(queue.Position, Is.EqualTo(5_000));
            Assert.That(queue.Changed, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
            Assert.That(someoneElses, Is.Null);
        }

        [Test]
        public async Task SavePlayQueue_WithNoSongs_ShouldClearTheQueue()
        {
            // Arrange
            var album = await _client.GetAlbum(_credentials, "al-1");
            await _client.SavePlayQueue(_credentials, [album!.Song[0].Id], album.Song[0].Id, 5_000);

            // Act
            await _client.SavePlayQueue(_credentials, [], null, 0);

            // Assert
            Assert.That(await _client.GetPlayQueue(_credentials), Is.Null);
        }

        [Test]
        public async Task GetCoverArt_ShouldGenerateAnImageForKnownAlbums()
        {
            // Act
            var cover = await _client.GetCoverArt(_credentials, "al-1", 300);
            var missing = await _client.GetCoverArt(_credentials, "missing", 300);

            // Assert
            Assert.That(cover, Is.Not.Null);
            await using var content = cover!.Content;
            Assert.That(cover.ContentType, Is.EqualTo("image/svg+xml"));
            Assert.That(missing, Is.Null);
        }

        [Test]
        public async Task Stream_WithRange_ShouldReturnThatSliceOfTheAudio()
        {
            // Arrange
            var album = await _client.GetAlbum(_credentials, "al-1");
            var songId = album!.Song[0].Id;

            // Act
            var full = await _client.Stream(_credentials, songId, 0, null, null);
            var partial = await _client.Stream(_credentials, songId, 0, null, "bytes=100-199");

            // Assert
            await using var fullContent = full!.Content;
            await using var partialContent = partial!.Content;
            Assert.That(full.ContentType, Is.EqualTo("audio/wav"));
            Assert.That(full.IsPartial, Is.False);
            Assert.That(partial.IsPartial, Is.True);
            Assert.That(partial.ContentLength, Is.EqualTo(100));
            Assert.That(partial.ContentRange, Is.EqualTo($"bytes 100-199/{full.ContentLength}"));
        }

        [Test]
        public async Task Stream_WhenSongMissing_ShouldReturnNull()
        {
            // Act
            var stream = await _client.Stream(_credentials, "missing", 0, null, null);

            // Assert
            Assert.That(stream, Is.Null);
        }

        [Test]
        public async Task GetSong_ShouldFindTheSong()
        {
            // Act
            var song = await _client.GetSong(_credentials, "al-1-tr-1");

            // Assert
            Assert.That(song, Is.Not.Null);
            Assert.That(song!.Title, Is.EqualTo("Harbour Lights"));
        }

        [Test]
        public async Task GetSong_WhenUnknown_ShouldReturnNull()
        {
            // Act
            var song = await _client.GetSong(_credentials, "missing");

            // Assert
            Assert.That(song, Is.Null);
        }

        [Test]
        public async Task GetLyrics_ForASyncedAlbum_ShouldReturnTimedLinesWithinTheSong()
        {
            // Arrange
            var song = (await _client.GetSong(_credentials, "al-1-tr-1"))!;

            // Act
            var lyrics = await _client.GetLyrics(_credentials, "al-1-tr-1");

            // Assert
            var single = lyrics!.Single();
            Assert.That(single.Synced, Is.True);
            Assert.That(single.Line.Select(x => x.Value), Has.Some.Contains("Harbour Lights"));
            Assert.That(single.Line.Select(x => x.Start!.Value), Is.Ordered.Ascending);
            Assert.That(single.Line.Last().Start, Is.LessThan(song.Duration * 1000L));
        }

        [Test]
        public async Task GetLyrics_ForAPlainAlbum_ShouldReturnLinesWithoutTimes()
        {
            // Act
            var lyrics = await _client.GetLyrics(_credentials, "al-4-tr-1");

            // Assert
            var single = lyrics!.Single();
            Assert.That(single.Synced, Is.False);
            Assert.That(single.Line.Select(x => x.Start), Is.All.Null);
        }

        [Test]
        public async Task GetLyrics_ForASongWithoutLyrics_ShouldReturnEmpty()
        {
            // Act
            var lyrics = await _client.GetLyrics(_credentials, "al-7-tr-1");

            // Assert
            Assert.That(lyrics, Is.Empty);
        }

        [Test]
        public async Task GetLyrics_WhenUnknown_ShouldReturnNull()
        {
            // Act
            var lyrics = await _client.GetLyrics(_credentials, "missing");

            // Assert
            Assert.That(lyrics, Is.Null);
        }

        [Test]
        public async Task GetGenres_ShouldCountEveryAlbumTaggedWithEachGenre()
        {
            // Act
            var genres = await _client.GetGenres(_credentials);

            // Assert
            var indiePop = genres.Single(x => x.Value == "Indie Pop");
            Assert.That(indiePop.AlbumCount, Is.EqualTo(3));
            Assert.That(indiePop.SongCount, Is.EqualTo(19));
            Assert.That(genres.Select(x => x.Value), Is.EqualTo(new[] { "Dream Pop", "Electronic", "Folk", "Indie Pop", "Jazz", "Rock" }));
        }

        [Test]
        public async Task GetAlbumsByGenre_ShouldIncludeAlbumsWhoseSecondGenreMatches()
        {
            // Act
            var albums = await _client.GetAlbumsByGenre(_credentials, "Dream Pop", 60, 0);

            // Assert
            Assert.That(albums.Select(x => x.Name), Is.EqualTo(new[] { "Low Orbit", "Paper Moons" }));
        }

        [Test]
        public async Task GetSongsByGenre_ShouldPageThroughTheGenresSongs()
        {
            // Act
            var firstPage = await _client.GetSongsByGenre(_credentials, "Folk", 10, 0);
            var secondPage = await _client.GetSongsByGenre(_credentials, "Folk", 10, 10);

            // Assert
            Assert.That(firstPage, Has.Length.EqualTo(10));
            Assert.That(secondPage, Has.Length.EqualTo(3));
            Assert.That(firstPage.Concat(secondPage).Select(x => x.AlbumId).Distinct(), Is.EquivalentTo(new[] { "al-2", "al-6" }));
        }

        [Test]
        public async Task GetAlbumsByYear_ShouldReturnTheRangeOldestFirst()
        {
            // Act
            var nineties = await _client.GetAlbumsByYear(_credentials, 1990, 1999, 60, 0);
            var range = await _client.GetAlbumsByYear(_credentials, 2000, 2019, 60, 0);

            // Assert
            Assert.That(nineties.Select(x => x.Name), Is.EqualTo(new[] { "Northbound" }));
            Assert.That(range.Select(x => x.Year), Is.EqualTo(new int?[] { 2009, 2014 }));
        }

        [Test]
        public async Task GetRandomSongs_WithFilters_ShouldOnlyReturnMatchingSongs()
        {
            // Act
            var nineties = await _client.GetRandomSongs(_credentials, 500, null, 1990, 1999);
            var jazz = await _client.GetRandomSongs(_credentials, 500, "Jazz", null, null);

            // Assert
            Assert.That(nineties, Has.Length.EqualTo(7));
            Assert.That(nineties.Select(x => x.Year), Is.All.EqualTo(1998));
            Assert.That(jazz.Select(x => x.AlbumId), Is.All.EqualTo("al-5"));
        }
    }
}
