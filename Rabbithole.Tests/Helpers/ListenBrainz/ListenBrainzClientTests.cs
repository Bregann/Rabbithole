using Moq;
using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Helpers.ListenBrainz;
using System.Net;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.ListenBrainz
{
    [TestFixture]
    public class ListenBrainzClientTests
    {
        // Trimmed copies of real ListenBrainz replies
        private const string CreatedFor = """
            {"count":2,"offset":0,"playlist_count":46,"playlists":[
              {"playlist":{"annotation":"Daily jams","creator":"troi-bot","date":"2026-12-05T23:03:07.472486+00:00",
                "extension":{"https://musicbrainz.org/doc/jspf#playlist":{"additional_metadata":{"algorithm_metadata":{"source_patch":"daily-jams"},
                  "expires_at":"2026-12-19T23:03:01.207633"},"created_for":"rob","creator":"troi-bot","public":true}},
                "identifier":"https://listenbrainz.org/playlist/22c1d0ed-8ad1-4ad0-b9cd-06ee6bbfdd28","title":"Daily Jams for rob, 2026-12-06 Sun","track":[]}},
              {"playlist":{"annotation":"<p>Weekly</p>","creator":"listenbrainz","date":"2026-08-23T22:13:00.700111+00:00",
                "extension":{"https://musicbrainz.org/doc/jspf#playlist":{"additional_metadata":{"algorithm_metadata":{"source_patch":"weekly-exploration"},
                  "expires_at":"2026-09-06T22:12:57.892750+00:00"},"created_for":"rob","public":true}},
                "identifier":"https://listenbrainz.org/playlist/55f2a01f-3974-46ca-8461-a8a84886eba4","title":"Weekly Exploration for rob, week of 2026-08-24 Mon","track":[]}}
            ]}
            """;

        private const string Playlist = """
            {"playlist":{"annotation":"<p>Weekly</p>","creator":"listenbrainz","date":"2026-11-29T18:01:56.663284+00:00",
              "extension":{"https://musicbrainz.org/doc/jspf#playlist":{"additional_metadata":{"algorithm_metadata":{"source_patch":"weekly-exploration"}},
                "created_for":"mr_monkey","public":true}},
              "identifier":"https://listenbrainz.org/playlist/09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae","title":"Weekly Exploration for mr_monkey, week of 2026-11-09 Mon",
              "track":[{"album":"Moon Safari","creator":"Air & Beth Hirsch","duration":241360,
                "extension":{"https://musicbrainz.org/doc/jspf#track":{"added_by":"listenbrainz","additional_metadata":{
                  "artists":[{"artist_credit_name":"Air","artist_mbid":"cb67438a-7f50-4f2b-a6f1-2bb2729fd538","join_phrase":" & "},
                             {"artist_credit_name":"Beth Hirsch","artist_mbid":"e3b3de77-0e3f-4c51-b4f5-b99d6df42c66","join_phrase":""}],
                  "caa_id":1257682386,"caa_release_mbid":"4c55906c-349b-362d-922e-956762912b42"}}},
                "identifier":["https://musicbrainz.org/recording/579dac4e-abc2-4ffb-b85a-4c22f4f7ac47"],"title":"You Make It Easy"}]}}
            """;

        private const string ArtistStats = """
            {"payload":{"artists":[{"artist_mbid":"42689657-cbec-4f66-a9ed-80f939ea23ed","artist_name":"Morphine","listen_count":19},
              {"artist_mbid":null,"artist_name":"Massive Hassle","listen_count":18}],"count":2,"range":"month","user_id":"mr_monkey"}}
            """;

        private const string Listens = """
            {"payload":{"count":2,"latest_listen_ts":1765195200,"listens":[
              {"inserted_at":1765195210,"listened_at":1765195200,"recording_msid":"d23f4719-9212-49f0-ad08-ddbfbfc50d6f","user_name":"rob",
                "track_metadata":{"artist_name":"Portishead","track_name":"Glory Box","release_name":"Dummy",
                  "additional_info":{"duration_ms":306000,"submission_client":"navidrome","tracknumber":11},
                  "mbid_mapping":{"recording_mbid":"145f5c43-0ac2-4886-8b09-63d0e92ded5d","artists":[]}}},
              {"inserted_at":1765190000,"listened_at":1765189000,"recording_msid":"9b8c","user_name":"rob",
                "track_metadata":{"artist_name":"Air","track_name":"La femme d'argent",
                  "additional_info":{"duration":"429","recording_mbid":"c1b2"}}}],
              "user_id":"rob"}}
            """;

        private const string MissingUser = """{"code":404,"error":"Cannot find user: nobody"}""";

        private HttpClient _httpClient = null!;
        private List<HttpRequestMessage> _requests = null!;

        [SetUp]
        public void SetUp()
        {
            _requests = [];
        }

        [TearDown]
        public void TearDown()
        {
            _httpClient?.Dispose();
        }

        private ListenBrainzClient CreateClient(string body, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            _httpClient = new HttpClient(MockFactory.CreateHttpMessageHandler(body, statusCode: statusCode, requests: _requests).Object);
            return new ListenBrainzClient(_httpClient);
        }

        private ListenBrainzClient CreateClient(Mock<HttpMessageHandler> handler)
        {
            _httpClient = new HttpClient(handler.Object);
            return new ListenBrainzClient(_httpClient);
        }

        [Test]
        public async Task UserExists_WhenFound_ShouldReturnTrue()
        {
            // Arrange
            var client = CreateClient("""{"payload":{"count":147682}}""");

            // Act
            var result = await client.UserExists("mr monkey");

            // Assert
            Assert.That(result, Is.True);
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://api.listenbrainz.org/1/user/mr%20monkey/listen-count"));
        }

        [Test]
        public async Task UserExists_WhenMissing_ShouldReturnFalse()
        {
            // Arrange
            var client = CreateClient(MissingUser, HttpStatusCode.NotFound);

            // Act
            var result = await client.UserExists("nobody");

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task GetCreatedForPlaylists_ShouldReadEveryPlaylist()
        {
            // Arrange
            var client = CreateClient(CreatedFor);

            // Act
            var result = await client.GetCreatedForPlaylists("rob", 25);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://api.listenbrainz.org/1/user/rob/playlists/createdfor?count=25"));
            Assert.That(result, Has.Length.EqualTo(2));
            Assert.That(result![1].Title, Is.EqualTo("Weekly Exploration for rob, week of 2026-08-24 Mon"));
            Assert.That(result[1].GetId(), Is.EqualTo("55f2a01f-3974-46ca-8461-a8a84886eba4"));
            Assert.That(result[1].GetKind(), Is.EqualTo("weekly-exploration"));
            Assert.That(result[1].GetCreatedFor(), Is.EqualTo("rob"));
            Assert.That(result[1].Date?.ToUniversalTime(), Is.EqualTo(new DateTime(2026, 8, 23, 22, 13, 0, DateTimeKind.Utc)).Within(TimeSpan.FromSeconds(1)));
        }

        [Test]
        public async Task GetCreatedForPlaylists_WhenUserMissing_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(MissingUser, HttpStatusCode.NotFound);

            // Act
            var result = await client.GetCreatedForPlaylists("nobody", 25);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetPlaylist_ShouldReadTracksWithTheirCreditsAndCover()
        {
            // Arrange
            var client = CreateClient(Playlist);

            // Act
            var result = await client.GetPlaylist("09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae");

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://api.listenbrainz.org/1/playlist/09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae"));
            var track = result!.Track.Single();
            Assert.That(track.Title, Is.EqualTo("You Make It Easy"));
            Assert.That(track.Creator, Is.EqualTo("Air & Beth Hirsch"));
            Assert.That(track.Album, Is.EqualTo("Moon Safari"));
            Assert.That(track.Duration, Is.EqualTo(241360));
            Assert.That(track.GetRecordingMbid(), Is.EqualTo("579dac4e-abc2-4ffb-b85a-4c22f4f7ac47"));
            Assert.That(track.ToSongMatchQuery().ArtistNames, Is.EqualTo(new[] { "Air", "Beth Hirsch" }));
            Assert.That(track.GetCoverUrl(), Is.EqualTo("https://coverartarchive.org/release/4c55906c-349b-362d-922e-956762912b42/1257682386-250.jpg"));
        }

        [Test]
        public async Task GetPlaylist_WhenMissing_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient("""{"code":404,"error":"Cannot find playlist"}""", HttpStatusCode.NotFound);

            // Act
            var result = await client.GetPlaylist("00000000-0000-0000-0000-000000000000");

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetTopArtists_ShouldReadNamesAndCounts()
        {
            // Arrange
            var client = CreateClient(ArtistStats);

            // Act
            var result = await client.GetTopArtists("mr_monkey", ListenBrainzStatsRange.Month, 2);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://api.listenbrainz.org/1/stats/user/mr_monkey/artists?range=month&count=2"));
            Assert.That(result!.Select(x => x.ArtistName), Is.EqualTo(new[] { "Morphine", "Massive Hassle" }));
            Assert.That(result![0].ListenCount, Is.EqualTo(19));
            Assert.That(result[0].ArtistMbid, Is.EqualTo("42689657-cbec-4f66-a9ed-80f939ea23ed"));
        }

        [Test]
        public async Task GetListens_ShouldAskForListensBeforeTheTimeAndReadThem()
        {
            // Arrange
            var client = CreateClient(Listens);

            // Act
            var result = await client.GetListens("rob", new DateTime(2025, 12, 8, 12, 0, 0, DateTimeKind.Utc), 1000);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://api.listenbrainz.org/1/user/rob/listens?max_ts=1765195200&count=1000"));
            Assert.That(result, Has.Length.EqualTo(2));
            Assert.That(result![0].ListenedAt, Is.EqualTo(1765195200));
            Assert.That(result[0].TrackMetadata!.TrackName, Is.EqualTo("Glory Box"));
            Assert.That(result[0].TrackMetadata!.ReleaseName, Is.EqualTo("Dummy"));
            Assert.That(result[0].TrackMetadata!.AdditionalInfo!.DurationMs, Is.EqualTo(306000));
            Assert.That(result[0].TrackMetadata!.MbidMapping!.RecordingMbid, Is.EqualTo("145f5c43-0ac2-4886-8b09-63d0e92ded5d"));
            Assert.That(result[1].TrackMetadata!.AdditionalInfo!.Duration, Is.EqualTo(429), "some clients send numbers as strings");
            Assert.That(result[1].TrackMetadata!.AdditionalInfo!.RecordingMbid, Is.EqualTo("c1b2"));
            Assert.That(result[1].TrackMetadata!.ReleaseName, Is.Null);
        }

        [Test]
        public async Task GetListens_WhenUserMissing_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(MissingUser, HttpStatusCode.NotFound);

            // Act
            var result = await client.GetListens("nobody", DateTime.UtcNow, 1000);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetTopArtists_WhenNotCalculatedYet_ShouldReturnEmpty()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(HttpStatusCode.NoContent));

            // Act
            var result = await client.GetTopArtists("newcomer", ListenBrainzStatsRange.Month, 12);

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task GetTopArtists_WhenUserMissing_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(MissingUser, HttpStatusCode.NotFound);

            // Act
            var result = await client.GetTopArtists("nobody", ListenBrainzStatsRange.Month, 12);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetPlaylist_WhenRateLimited_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("""{"code":429,"error":"Too many requests"}""", HttpStatusCode.TooManyRequests);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetPlaylist("09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae"));
        }

        [Test]
        public async Task GetPlaylist_WhenReplyIsNotJson_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("<html>Bad gateway</html>", HttpStatusCode.OK);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetPlaylist("09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae"));
        }

        [Test]
        public async Task UserExists_WhenUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(_ => throw new HttpRequestException("No route to host")));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.UserExists("rob"));
        }
    }
}
