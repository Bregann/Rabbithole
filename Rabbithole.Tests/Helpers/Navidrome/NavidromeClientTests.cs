using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Navidrome;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Navidrome
{
    [TestFixture]
    public class NavidromeClientTests
    {
        private const string Ok = """{"subsonic-response":{"status":"ok","version":"1.16.1"}}""";
        private const string WrongCredentials = """{"subsonic-response":{"status":"failed","version":"1.16.1","error":{"code":40,"message":"Wrong username or password"}}}""";
        private const string NotFound = """{"subsonic-response":{"status":"failed","version":"1.16.1","error":{"code":70,"message":"Not found"}}}""";
        private const string ServerError = """{"subsonic-response":{"status":"failed","version":"1.16.1","error":{"code":0,"message":"Something broke"}}}""";

        private static readonly NavidromeCredentials _credentials = new() { Username = "ben", Password = "secret" };

        private HttpClient _httpClient = null!;
        private List<HttpRequestMessage> _requests = null!;
        private List<string> _requestBodies = null!;

        [SetUp]
        public void SetUp()
        {
            _requests = [];
            _requestBodies = [];
        }

        [TearDown]
        public void TearDown()
        {
            _httpClient?.Dispose();
        }

        private NavidromeClient CreateClient(Mock<HttpMessageHandler> handler, string navidromeUrl = "https://music.test/")
        {
            _httpClient = new HttpClient(handler.Object);
            var settings = MockFactory.CreateEnvironmentalSettingHelper(new() { { EnvironmentalSettingEnum.NavidromeUrl, navidromeUrl } });
            return new NavidromeClient(_httpClient, settings.Object);
        }

        private NavidromeClient CreateClient(string body, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            return CreateClient(MockFactory.CreateHttpMessageHandler(body, statusCode: statusCode, requests: _requests));
        }

        /// <summary>Keeps each form it's sent too: the client disposes of a request's body once it's answered</summary>
        private NavidromeClient CreateFormClient(string body)
        {
            return CreateClient(MockFactory.CreateHttpMessageHandler(request =>
            {
                using var reader = new StreamReader(request.Content!.ReadAsStream());
                _requests.Add(request);
                _requestBodies.Add(reader.ReadToEnd());
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            }));
        }

        [Test]
        public async Task StartScan_ForAnAdmin_ShouldReturnTrue()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","scanStatus":{"scanning":true,"count":0,"folderCount":0,"lastScan":"2026-12-22T10:00:00.123456789Z"}}}""");

            // Act
            var started = await client.StartScan(_credentials);

            // Assert
            Assert.That(started, Is.True);
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/rest/startScan"));
        }

        [Test]
        public async Task StartScan_WhenTheUserIsNotAnAdmin_ShouldReturnFalse()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"failed","version":"1.16.1","error":{"code":50,"message":"User is not authorized for the given operation"}}}""");

            // Act
            var started = await client.StartScan(_credentials);

            // Assert
            Assert.That(started, Is.False);
        }

        [Test]
        public async Task StartScan_WhenNavidromeFails_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(ServerError);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.StartScan(_credentials));
        }

        [Test]
        public async Task GetScanStatus_ShouldReadWhetherItIsScanningAndWhenItLastDid()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","scanStatus":{"scanning":true,"count":12,"folderCount":3,"lastScan":"2026-12-22T10:00:00.123456789Z"}}}""");

            // Act
            var status = await client.GetScanStatus(_credentials);

            // Assert
            Assert.That(status.Scanning, Is.True);
            Assert.That(status.Count, Is.EqualTo(12));
            Assert.That(status.LastScan, Is.EqualTo("2026-12-22T10:00:00.123456789Z"));
        }

        [Test]
        public async Task Ping_ShouldSignWithTokenAuthAndNeverSendThePassword()
        {
            // Arrange
            var client = CreateClient(Ok);

            // Act
            var result = await client.Ping(_credentials);

            // Assert
            Assert.That(result, Is.True);
            var uri = _requests.Single().RequestUri!;
            var query = HttpUtility.ParseQueryString(uri.Query);
            var expectedToken = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes("secret" + query["s"]))).ToLowerInvariant();

            Assert.That(uri.GetLeftPart(UriPartial.Path), Is.EqualTo("https://music.test/rest/ping"));
            Assert.That(query["u"], Is.EqualTo("ben"));
            Assert.That(query["t"], Is.EqualTo(expectedToken));
            Assert.That(query["f"], Is.EqualTo("json"));
            Assert.That(query["c"], Is.EqualTo("rabbithole"));
            Assert.That(uri.Query, Does.Not.Contain("secret"));
        }

        [Test]
        public async Task Ping_WithWrongCredentials_ShouldReturnFalse()
        {
            // Arrange
            var client = CreateClient(WrongCredentials);

            // Act
            var result = await client.Ping(_credentials);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task Ping_WithAnyOtherSubsonicError_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(ServerError);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Ping(_credentials));
        }

        [Test]
        public async Task Ping_WhenHttpFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("", HttpStatusCode.BadGateway);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Ping(_credentials));
        }

        [Test]
        public async Task Ping_WhenBodyIsNotSubsonicJson_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("<html>Login</html>");

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Ping(_credentials));
        }

        [Test]
        public async Task Ping_WhenNavidromeUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(_ => throw new HttpRequestException("Connection refused")));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Ping(_credentials));
        }

        [Test]
        public async Task GetAlbum_ShouldParseAlbumWithSongs()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","album":{"id":"al-1","name":"Paper Moons","artist":"The Lowlands","songCount":2,
                "song":[{"id":"s-1","title":"Harbour Lights","duration":201,"track":1},{"id":"s-2","title":"Paper Cranes","duration":180,"track":2}]}}}
                """);

            // Act
            var album = await client.GetAlbum(_credentials, "al-1");

            // Assert
            Assert.That(album, Is.Not.Null);
            Assert.That(album!.Name, Is.EqualTo("Paper Moons"));
            Assert.That(album.Song.Select(x => x.Title), Is.EqualTo(new[] { "Harbour Lights", "Paper Cranes" }));
            Assert.That(HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query)["id"], Is.EqualTo("al-1"));
        }

        [Test]
        public async Task GetAlbum_WhenNotFound_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(NotFound);

            // Act
            var album = await client.GetAlbum(_credentials, "missing");

            // Assert
            Assert.That(album, Is.Null);
        }

        [Test]
        public async Task GetSong_ShouldParseTheSong()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","song":{"id":"s-1","title":"Harbour Lights","artist":"The Lowlands","albumId":"al-1","duration":201}}}
                """);

            // Act
            var song = await client.GetSong(_credentials, "s-1");

            // Assert
            Assert.That(song?.Title, Is.EqualTo("Harbour Lights"));
            Assert.That(song?.Duration, Is.EqualTo(201));
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/rest/getSong"));
            Assert.That(HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query)["id"], Is.EqualTo("s-1"));
        }

        [Test]
        public async Task GetSong_WhenNotFound_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(NotFound);

            // Act
            var song = await client.GetSong(_credentials, "missing");

            // Assert
            Assert.That(song, Is.Null);
        }

        [Test]
        public async Task GetSimilarSongs_ShouldAskForTheCountAndParseTheSongs()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","similarSongs2":{"song":[{"id":"s-7","title":"Tidewater","artist":"Marlow Pike"},{"id":"s-9","title":"Sea Glass","artist":"Ada Wren"}]}}}
                """);

            // Act
            var songs = await client.GetSimilarSongs(_credentials, "s-1", 25);

            // Assert
            Assert.That(songs.Select(x => x.Id), Is.EqualTo(new[] { "s-7", "s-9" }));
            var request = _requests.Single().RequestUri!;
            Assert.That(request.AbsolutePath, Is.EqualTo("/rest/getSimilarSongs2"));
            Assert.That(HttpUtility.ParseQueryString(request.Query)["id"], Is.EqualTo("s-1"));
            Assert.That(HttpUtility.ParseQueryString(request.Query)["count"], Is.EqualTo("25"));
        }

        [Test]
        public async Task GetSimilarSongs_WhenNavidromeKnowsNone_ShouldReturnEmpty()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","similarSongs2":{}}}""");

            // Act
            var songs = await client.GetSimilarSongs(_credentials, "s-1", 25);

            // Assert
            Assert.That(songs, Is.Empty);
        }

        [Test]
        public async Task GetSimilarSongs_WhenIdNotFound_ShouldReturnEmpty()
        {
            // Arrange
            var client = CreateClient(NotFound);

            // Act
            var songs = await client.GetSimilarSongs(_credentials, "missing", 25);

            // Assert
            Assert.That(songs, Is.Empty);
        }

        [Test]
        public async Task GetArtists_ShouldFlattenTheIndexes()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","artists":{"index":[
                {"name":"A","artist":[{"id":"ar-1","name":"Ada Wren","albumCount":2}]},
                {"name":"T","artist":[{"id":"ar-2","name":"The Lowlands","albumCount":1}]}]}}}
                """);

            // Act
            var artists = await client.GetArtists(_credentials);

            // Assert
            Assert.That(artists.Select(x => x.Name), Is.EqualTo(new[] { "Ada Wren", "The Lowlands" }));
        }

        [Test]
        public async Task GetAlbumList_WhenEmpty_ShouldReturnEmptyArray()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","albumList2":{}}}""");

            // Act
            var albums = await client.GetAlbumList(_credentials, NavidromeAlbumListType.Newest, 20, 0);

            // Assert
            Assert.That(albums, Is.Empty);
        }

        [Test]
        public async Task GetGenres_ShouldReturnEachGenreWithItsCounts()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","genres":{"genre":[
                {"value":"Folk","songCount":13,"albumCount":2},
                {"value":"Jazz","songCount":5,"albumCount":1}]}}}
                """);

            // Act
            var genres = await client.GetGenres(_credentials);

            // Assert
            Assert.That(genres.Select(x => x.Value), Is.EqualTo(new[] { "Folk", "Jazz" }));
            Assert.That(genres[0].SongCount, Is.EqualTo(13));
            Assert.That(genres[0].AlbumCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GetGenres_WhenNone_ShouldReturnEmptyArray()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","genres":{}}}""");

            // Act
            var genres = await client.GetGenres(_credentials);

            // Assert
            Assert.That(genres, Is.Empty);
        }

        [Test]
        public async Task GetSongsByGenre_ShouldSendTheGenreAndPage()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","songsByGenre":{"song":[{"id":"s-1","title":"Tidewater","genre":"Folk"}]}}}
                """);

            // Act
            var songs = await client.GetSongsByGenre(_credentials, "Folk & Country", 100, 200);

            // Assert
            Assert.That(songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1" }));
            var query = HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query);
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/rest/getSongsByGenre"));
            Assert.That(query["genre"], Is.EqualTo("Folk & Country"));
            Assert.That(query["count"], Is.EqualTo("100"));
            Assert.That(query["offset"], Is.EqualTo("200"));
        }

        [Test]
        public async Task GetSongs_ShouldAskForOnePageOfEverySong()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","searchResult3":{"song":[
                {"id":"s-1","title":"Tidewater","size":1234,"replayGain":{"trackGain":-7.25,"trackPeak":0.98}},{"id":"s-2","title":"Untagged","replayGain":{}}]}}}
                """);

            // Act
            var songs = await client.GetSongs(_credentials, 500, 1000);

            // Assert
            Assert.That(songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1", "s-2" }));
            Assert.That(songs[0].ReplayGain!.TrackGain, Is.EqualTo(-7.25));
            Assert.That(songs[1].ReplayGain!.TrackGain, Is.Null);
            var query = HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query);
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/rest/search3"));
            Assert.That(query["query"], Is.EqualTo("\"\""));
            Assert.That(query["artistCount"], Is.EqualTo("0"));
            Assert.That(query["albumCount"], Is.EqualTo("0"));
            Assert.That(query["songCount"], Is.EqualTo("500"));
            Assert.That(query["songOffset"], Is.EqualTo("1000"));
        }

        [Test]
        public async Task GetSongs_PastTheLastPage_ShouldReturnNone()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","searchResult3":{}}}""");

            // Act
            var songs = await client.GetSongs(_credentials, 500, 5000);

            // Assert
            Assert.That(songs, Is.Empty);
        }

        [Test]
        public async Task GetAlbumsByGenre_ShouldAskForTheByGenreList()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","albumList2":{"album":[
                {"id":"al-1","name":"Northbound","genres":[{"name":"Folk"},{"name":"Rock"}]}]}}}
                """);

            // Act
            var albums = await client.GetAlbumsByGenre(_credentials, "Folk", 60, 0);

            // Assert
            Assert.That(albums.Single().Genres.Select(x => x.Name), Is.EqualTo(new[] { "Folk", "Rock" }));
            var query = HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query);
            Assert.That(query["type"], Is.EqualTo("byGenre"));
            Assert.That(query["genre"], Is.EqualTo("Folk"));
            Assert.That(query["size"], Is.EqualTo("60"));
            Assert.That(query["offset"], Is.EqualTo("0"));
        }

        [Test]
        public async Task GetAlbumsByYear_ShouldAskForTheByYearList()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","albumList2":{"album":[{"id":"al-6","name":"Northbound","year":1998}]}}}""");

            // Act
            var albums = await client.GetAlbumsByYear(_credentials, 1990, 1999, 60, 120);

            // Assert
            Assert.That(albums.Single().Year, Is.EqualTo(1998));
            var query = HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query);
            Assert.That(query["type"], Is.EqualTo("byYear"));
            Assert.That(query["fromYear"], Is.EqualTo("1990"));
            Assert.That(query["toYear"], Is.EqualTo("1999"));
            Assert.That(query["offset"], Is.EqualTo("120"));
        }

        [Test]
        public async Task GetRandomSongs_WithFilters_ShouldSendOnlyTheFiltersGiven()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","randomSongs":{"song":[{"id":"s-1","title":"Timber"}]}}}""");

            // Act
            var songs = await client.GetRandomSongs(_credentials, 500, null, 1990, 1999);

            // Assert
            Assert.That(songs.Select(x => x.Id), Is.EqualTo(new[] { "s-1" }));
            var query = HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query);
            Assert.That(query["size"], Is.EqualTo("500"));
            Assert.That(query["fromYear"], Is.EqualTo("1990"));
            Assert.That(query["toYear"], Is.EqualTo("1999"));
            Assert.That(query["genre"], Is.Null);
        }

        [Test]
        public async Task GetRandomSongs_WithGenre_ShouldSendTheGenre()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","randomSongs":{}}}""");

            // Act
            var songs = await client.GetRandomSongs(_credentials, 200, "Jazz", null, null);

            // Assert
            Assert.That(songs, Is.Empty);
            var query = HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query);
            Assert.That(query["genre"], Is.EqualTo("Jazz"));
            Assert.That(query["fromYear"], Is.Null);
            Assert.That(query["toYear"], Is.Null);
        }

        [Test]
        public async Task UpdatePlaylist_ShouldSendEverySongAndIndex()
        {
            // Arrange
            var client = CreateClient(Ok);

            // Act
            var result = await client.UpdatePlaylist(_credentials, "pl-1", "New Name", ["s-1", "s-2"], [3]);

            // Assert
            Assert.That(result, Is.True);
            var query = HttpUtility.ParseQueryString(_requests.Single().RequestUri!.Query);
            Assert.That(query["playlistId"], Is.EqualTo("pl-1"));
            Assert.That(query["name"], Is.EqualTo("New Name"));
            Assert.That(query.GetValues("songIdToAdd"), Is.EqualTo(new[] { "s-1", "s-2" }));
            Assert.That(query["songIndexToRemove"], Is.EqualTo("3"));
        }

        [Test]
        public async Task UpdatePlaylist_WhenNotFound_ShouldReturnFalse()
        {
            // Arrange
            var client = CreateClient(NotFound);

            // Act
            var result = await client.UpdatePlaylist(_credentials, "missing", null, [], []);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task Stream_ShouldPassRangeThroughAndReturnPartialContent()
        {
            // Arrange
            var handler = MockFactory.CreateHttpMessageHandler(request =>
            {
                _requests.Add(request);
                var response = new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = new ByteArrayContent([1, 2, 3]) };
                response.Content.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
                response.Content.Headers.ContentRange = new ContentRangeHeaderValue(100, 102, 1000);
                response.Headers.AcceptRanges.Add("bytes");
                return response;
            });
            var client = CreateClient(handler);

            // Act
            var stream = await client.Stream(_credentials, "s-1", 320, "mp3", "bytes=100-");

            // Assert
            Assert.That(stream, Is.Not.Null);
            await using var content = stream!.Content;
            Assert.That(stream.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(stream.IsPartial, Is.True);
            Assert.That(stream.AcceptsRanges, Is.True);
            Assert.That(stream.ContentRange, Is.EqualTo("bytes 100-102/1000"));

            var request = _requests.Single();
            var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
            Assert.That(request.Headers.GetValues("Range").Single(), Is.EqualTo("bytes=100-"));
            Assert.That(query["maxBitRate"], Is.EqualTo("320"));
            Assert.That(query["format"], Is.EqualTo("mp3"));
            Assert.That(query["estimateContentLength"], Is.EqualTo("true"));
        }

        [Test]
        public async Task Stream_WhenNavidromeAnswersWithNotFoundJson_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(NotFound);

            // Act
            var stream = await client.Stream(_credentials, "missing", 0, null, null);

            // Assert
            Assert.That(stream, Is.Null);
        }

        [Test]
        public async Task GetCoverArt_WhenNavidromeAnswersWithAnotherError_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(ServerError);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetCoverArt(_credentials, "al-1", 300));
        }

        [Test]
        public async Task SavePlayQueue_ShouldSendSongsCurrentAndPosition()
        {
            // Arrange
            var client = CreateFormClient(Ok);

            // Act
            await client.SavePlayQueue(_credentials, ["s-1", "s-2"], "s-2", 42_000);

            // Assert
            var form = HttpUtility.ParseQueryString(_requestBodies.Single());
            Assert.That(form.GetValues("id"), Is.EqualTo(new[] { "s-1", "s-2" }));
            Assert.That(form["current"], Is.EqualTo("s-2"));
            Assert.That(form["position"], Is.EqualTo("42000"));
        }

        [Test]
        public async Task SavePlayQueue_WithALongQueue_ShouldKeepTheAddressShortEnoughForAProxy()
        {
            // Arrange
            var client = CreateFormClient(Ok);
            var songIds = Enumerable.Range(0, 1000).Select(x => $"s5IynCtCRVliEX3We9{x:D4}").ToArray();

            // Act
            await client.SavePlayQueue(_credentials, songIds, songIds[0], 0);

            // Assert
            Assert.That(_requests.Single().Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Has.Length.LessThan(1000));
            Assert.That(HttpUtility.ParseQueryString(_requestBodies.Single()).GetValues("id"), Is.EqualTo(songIds));
        }

        [Test]
        public async Task GetLyrics_ShouldParseTheStructuredLyrics()
        {
            // Arrange
            var client = CreateClient("""
                {"subsonic-response":{"status":"ok","version":"1.16.1","openSubsonic":true,"lyricsList":{"structuredLyrics":[
                {"displayArtist":"The Lowlands","displayTitle":"Harbour Lights","lang":"eng","offset":-100,"synced":true,
                "line":[{"start":1200,"value":"First line"},{"start":5400,"value":"Second line"}]},
                {"lang":"xxx","synced":false,"line":[{"value":"Plain line"}]}]}}}
                """);

            // Act
            var lyrics = await client.GetLyrics(_credentials, "s-1");

            // Assert
            Assert.That(lyrics, Is.Not.Null);
            Assert.That(lyrics!, Has.Length.EqualTo(2));
            Assert.That(lyrics[0].Synced, Is.True);
            Assert.That(lyrics[0].Offset, Is.EqualTo(-100));
            Assert.That(lyrics[0].Line.Select(x => x.Start), Is.EqualTo(new long?[] { 1200, 5400 }));
            Assert.That(lyrics[0].Line.Select(x => x.Value), Is.EqualTo(new[] { "First line", "Second line" }));
            Assert.That(lyrics[1].Line.Single().Start, Is.Null);
            var uri = _requests.Single().RequestUri!;
            Assert.That(uri.GetLeftPart(UriPartial.Path), Is.EqualTo("https://music.test/rest/getLyricsBySongId"));
            Assert.That(HttpUtility.ParseQueryString(uri.Query)["id"], Is.EqualTo("s-1"));
        }

        [Test]
        public async Task GetLyrics_WhenTheSongHasNone_ShouldReturnEmpty()
        {
            // Arrange
            var client = CreateClient("""{"subsonic-response":{"status":"ok","version":"1.16.1","lyricsList":{}}}""");

            // Act
            var lyrics = await client.GetLyrics(_credentials, "s-1");

            // Assert
            Assert.That(lyrics, Is.Empty);
        }

        [Test]
        public async Task GetLyrics_WhenSongNotFound_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(NotFound);

            // Act
            var lyrics = await client.GetLyrics(_credentials, "missing");

            // Assert
            Assert.That(lyrics, Is.Null);
        }

        [Test]
        public async Task GetLyrics_WhenNavidromeHasNoLyricsEndpoint_ShouldThrow()
        {
            // Arrange
            var client = CreateClient("404 page not found", HttpStatusCode.NotFound);
            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetLyrics(_credentials, "s-1"));
        }
    }
}
