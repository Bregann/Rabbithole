using Moq;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Lidarr;
using System.Net;
using System.Text;
using System.Text.Json;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Lidarr
{
    [TestFixture]
    public class LidarrClientTests
    {
        private const string ForeignAlbumId = "0b3f6c1e-1d2a-4c55-9a0b-0f6e0b1c2d3e";
        private const string ForeignArtistId = "5c1a1b8e-2f3d-4e9a-8a6b-7d0c9e1f2a3b";

        // Trimmed copies of Lidarr's own replies
        private const string Releases = """
            [{"guid":"Slskd-1","indexerId":3,"indexer":"Slskd","title":"Cinder Coast - Afterglow Avenue (2021) [FLAC] [12 tracks]","size":350000000,
              "protocol":"SoulseekDownloadProtocol","quality":{"quality":{"id":6,"name":"FLAC"}},"rejected":false,"rejections":[],"ageHours":1.5},
             {"guid":"https://lantern.test/1","indexerId":1,"indexer":"Lantern","title":"Cinder Coast - Afterglow Avenue [MP3 320]","size":110000000,
              "protocol":"torrent","seeders":12,"leechers":1,"quality":{"quality":{"id":2,"name":"MP3-320"}},"rejected":true,"rejections":["Not an upgrade"]}]
            """;

        private const string Queue = """
            {"page":1,"pageSize":500,"totalRecords":1,"records":[{"id":9,"artistId":7,"albumId":42,"title":"Cinder Coast - Afterglow Avenue",
              "size":1000,"sizeleft":250,"status":"downloading","trackedDownloadStatus":"ok","trackedDownloadState":"downloading",
              "statusMessages":[{"title":"x","messages":["Waiting"]}],"protocol":"torrent"}]}
            """;

        private HttpClient _httpClient = null!;
        private List<HttpRequestMessage> _requests = null!;
        private List<string> _bodies = null!;

        private static readonly Dictionary<EnvironmentalSettingEnum, string> _settings = new()
        {
            { EnvironmentalSettingEnum.LidarrUrl, "http://lidarr.test:8686/" },
            { EnvironmentalSettingEnum.LidarrApiKey, "lidarr-key" }
        };

        [SetUp]
        public void SetUp()
        {
            _requests = [];
            _bodies = [];
        }

        [TearDown]
        public void TearDown()
        {
            _httpClient?.Dispose();
        }

        private LidarrClient CreateClient(string body, HttpStatusCode statusCode = HttpStatusCode.OK, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            var handler = MockFactory.CreateHttpMessageHandler(request =>
            {
                _requests.Add(request);
                _bodies.Add(request.Content?.ReadAsStringAsync().GetAwaiter().GetResult() ?? "");
                return new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            });

            _httpClient = new HttpClient(handler.Object);
            return new LidarrClient(_httpClient, MockFactory.CreateEnvironmentalSettingHelper(settings ?? _settings).Object);
        }

        [Test]
        public void IsConfigured_WithUrlAndKey_ShouldBeTrue()
        {
            // Arrange
            var client = CreateClient("[]");

            // Assert
            Assert.That(client.IsConfigured, Is.True);
        }

        [Test]
        public void IsConfigured_WithoutTheKey_ShouldBeFalse()
        {
            // Arrange
            var client = CreateClient("[]", settings: new() { { EnvironmentalSettingEnum.LidarrUrl, "http://lidarr.test" } });

            // Assert
            Assert.That(client.IsConfigured, Is.False);
        }

        [Test]
        public async Task LookupArtists_WhenNotConfigured_ShouldThrowInvalidOperation()
        {
            // Arrange
            var client = CreateClient("[]", settings: []);

            // Act / Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.LookupArtists("Cinder"));
            Assert.That(_requests, Is.Empty);
        }

        [Test]
        public async Task LookupArtists_ShouldSendTheKeyAndEscapeTheTerm()
        {
            // Arrange
            var client = CreateClient("""[{"artistName":"Harbour & Hill","foreignArtistId":"abc"}]""");

            // Act
            var result = await client.LookupArtists("Harbour & Hill");

            // Assert
            var request = _requests.Single();
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo("http://lidarr.test:8686/api/v1/artist/lookup?term=Harbour%20%26%20Hill"));
            Assert.That(request.Headers.GetValues("X-Api-Key").Single(), Is.EqualTo("lidarr-key"));
            Assert.That(result.Single().ArtistName, Is.EqualTo("Harbour & Hill"));
        }

        [Test]
        public async Task GetArtistByForeignId_WhenNotAGuid_ShouldReturnNullWithoutAsking()
        {
            // Arrange
            var client = CreateClient("[]");

            // Act
            var result = await client.GetArtistByForeignId("not-a-guid");

            // Assert
            Assert.That(result, Is.Null);
            Assert.That(_requests, Is.Empty);
        }

        [Test]
        public async Task GetArtistByForeignId_ShouldAskByMbidAndPickTheMatch()
        {
            // Arrange
            var client = CreateClient($$"""[{"id":7,"artistName":"Cinder Coast","foreignArtistId":"{{ForeignArtistId}}"}]""");

            // Act
            var result = await client.GetArtistByForeignId(ForeignArtistId);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo($"http://lidarr.test:8686/api/v1/artist?mbId={ForeignArtistId}"));
            Assert.That(result!.Id, Is.EqualTo(7));
        }

        [Test]
        public async Task GetAlbumByForeignId_WhenLidarrDoesNotHaveIt_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient("[]");

            // Act
            var result = await client.GetAlbumByForeignId(ForeignAlbumId);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetArtist_WhenMissing_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient("""{"message":"NotFound"}""", HttpStatusCode.NotFound);

            // Act
            var result = await client.GetArtist(99);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetAlbums_WithNoIds_ShouldReturnNothingWithoutAsking()
        {
            // Arrange
            var client = CreateClient("[]");

            // Act
            var result = await client.GetAlbums([]);

            // Assert
            Assert.That(result, Is.Empty);
            Assert.That(_requests, Is.Empty);
        }

        [Test]
        public async Task GetAlbums_ShouldAskForEachIdAndKeepOnlyThoseAskedFor()
        {
            // Arrange
            var client = CreateClient("""[{"id":1,"title":"A"},{"id":2,"title":"B"},{"id":3,"title":"C"}]""");

            // Act
            var result = await client.GetAlbums([1, 3, 3]);

            // Assert
            Assert.That(_requests.Single().RequestUri!.Query, Is.EqualTo("?albumIds=1&albumIds=3"));
            Assert.That(result.Select(x => x.Title), Is.EqualTo(new[] { "A", "C" }));
        }

        [Test]
        public async Task AddAlbum_ShouldPostTheAlbumWithItsArtistAndOptions()
        {
            // Arrange
            var client = CreateClient("""{"id":42,"title":"Afterglow Avenue","artistId":7}""");
            var album = new LidarrAlbum
            {
                Title = "Afterglow Avenue",
                ForeignAlbumId = ForeignAlbumId,
                Monitored = true,
                AddOptions = new LidarrAlbumAddOptions { SearchForNewAlbum = true },
                Artist = new LidarrArtist { ArtistName = "Cinder Coast", ForeignArtistId = ForeignArtistId, QualityProfileId = 1, MetadataProfileId = 2, RootFolderPath = "/music" }
            };

            // Act
            var result = await client.AddAlbum(album);

            // Assert
            Assert.That(_requests.Single().Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/v1/album"));
            using var body = JsonDocument.Parse(_bodies.Single());
            Assert.That(body.RootElement.TryGetProperty("id", out _), Is.False);
            Assert.That(body.RootElement.GetProperty("foreignAlbumId").GetString(), Is.EqualTo(ForeignAlbumId));
            Assert.That(body.RootElement.GetProperty("addOptions").GetProperty("searchForNewAlbum").GetBoolean(), Is.True);
            Assert.That(body.RootElement.GetProperty("artist").GetProperty("rootFolderPath").GetString(), Is.EqualTo("/music"));
            Assert.That(result.Id, Is.EqualTo(42));
        }

        [Test]
        public async Task AddAlbum_WhenLidarrRejectsIt_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("""[{"propertyName":"ForeignAlbumId","errorMessage":"This album has already been added"}]""", HttpStatusCode.BadRequest);

            // Act / Assert
            var ex = await Assert.ThrowsAsync<ExternalServiceException>(() => client.AddAlbum(new LidarrAlbum { ForeignAlbumId = ForeignAlbumId }));
            Assert.That(ex!.Message, Is.EqualTo("Lidarr add album returned HTTP 400"));
        }

        [Test]
        public async Task SetAlbumsMonitored_ShouldPutTheIds()
        {
            // Arrange
            var client = CreateClient("");

            // Act
            await client.SetAlbumsMonitored([42], true);

            // Assert
            Assert.That(_requests.Single().Method, Is.EqualTo(HttpMethod.Put));
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/v1/album/monitor"));
            Assert.That(_bodies.Single(), Is.EqualTo("""{"albumIds":[42],"monitored":true}"""));
        }

        [Test]
        public void GetArtistPageUrl_ShouldPointAtLidarrsArtistPage()
        {
            // Arrange
            var client = CreateClient("");

            // Act
            var url = client.GetArtistPageUrl("5c1a1b8e-2f3d-4e9a-8a6b-7d0c9e1f2a3b");

            // Assert
            Assert.That(url, Does.EndWith("/artist/5c1a1b8e-2f3d-4e9a-8a6b-7d0c9e1f2a3b"));
            Assert.That(url, Does.Not.Contain("//artist"));
        }

        [Test]
        public async Task SetArtistMonitored_ShouldPutOnlyTheMonitoringToTheEditor()
        {
            // Arrange
            var client = CreateClient("[]", HttpStatusCode.Accepted);

            // Act
            await client.SetArtistMonitored(7, true, "all");

            // Assert
            Assert.That(_requests.Single().Method, Is.EqualTo(HttpMethod.Put));
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/v1/artist/editor"));
            Assert.That(_bodies.Single(), Is.EqualTo("""{"artistIds":[7],"monitored":true,"monitorNewItems":"all"}"""));
        }

        [Test]
        public async Task SetArtistMonitored_WithoutNewItems_ShouldLeaveThemOut()
        {
            // Arrange
            var client = CreateClient("[]", HttpStatusCode.Accepted);

            // Act
            await client.SetArtistMonitored(7, true, null);

            // Assert
            Assert.That(_bodies.Single(), Is.EqualTo("""{"artistIds":[7],"monitored":true}"""));
        }

        [Test]
        public async Task SearchAlbums_ShouldSendTheAlbumSearchCommand()
        {
            // Arrange
            var client = CreateClient("""{"id":1,"name":"AlbumSearch"}""", HttpStatusCode.Created);

            // Act
            await client.SearchAlbums([42]);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/v1/command"));
            using var body = JsonDocument.Parse(_bodies.Single());
            Assert.That(body.RootElement.GetProperty("name").GetString(), Is.EqualTo("AlbumSearch"));
            Assert.That(body.RootElement.GetProperty("albumIds")[0].GetInt32(), Is.EqualTo(42));
        }

        [Test]
        public async Task GetReleases_ShouldReadEachRelease()
        {
            // Arrange
            var client = CreateClient(Releases);

            // Act
            var result = await client.GetReleases(42);

            // Assert
            Assert.That(_requests.Single().RequestUri!.PathAndQuery, Is.EqualTo("/api/v1/release?albumId=42"));
            Assert.That(result, Has.Length.EqualTo(2));
            Assert.That(result[0].Protocol, Is.EqualTo("SoulseekDownloadProtocol"));
            Assert.That(result[0].Quality!.Quality!.Name, Is.EqualTo("FLAC"));
            Assert.That(result[0].Seeders, Is.Null);
            Assert.That(result[1].Seeders, Is.EqualTo(12));
            Assert.That(result[1].Rejections, Is.EqualTo(new[] { "Not an upgrade" }));
        }

        [Test]
        public async Task GetReleases_WhenLidarrIsUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            var handler = MockFactory.CreateHttpMessageHandler(_ => throw new HttpRequestException("refused"));
            _httpClient = new HttpClient(handler.Object);
            var client = new LidarrClient(_httpClient, MockFactory.CreateEnvironmentalSettingHelper(_settings).Object);

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReleases(42));
        }

        [Test]
        public async Task GetReleases_WhenTheKeyIsWrong_ShouldSaySo()
        {
            // Arrange
            var client = CreateClient("", HttpStatusCode.Unauthorized);

            // Act / Assert
            var ex = await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReleases(42));
            Assert.That(ex!.Message, Is.EqualTo("Lidarr refused the API key (release search)"));
        }

        [Test]
        public async Task GetReleases_WhenTheReplyIsNotJson_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("<html>proxy error</html>");

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReleases(42));
        }

        [Test]
        public async Task GrabRelease_ShouldPostTheGuidAndIndexer()
        {
            // Arrange
            var client = CreateClient("{}");

            // Act
            var result = await client.GrabRelease("Slskd-1", 3);

            // Assert
            Assert.That(result, Is.True);
            Assert.That(_requests.Single().Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(_bodies.Single(), Is.EqualTo("""{"guid":"Slskd-1","indexerId":3}"""));
        }

        [Test]
        public async Task GrabRelease_WhenTheSearchHasExpired_ShouldReturnFalse()
        {
            // Arrange
            var client = CreateClient("""{"message":"Couldn't find requested release in cache"}""", HttpStatusCode.NotFound);

            // Act
            var result = await client.GrabRelease("Slskd-1", 3);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task GrabRelease_WhenLidarrFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("boom", HttpStatusCode.InternalServerError);

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GrabRelease("Slskd-1", 3));
        }

        [Test]
        public async Task GetQueue_ShouldReadTheRecords()
        {
            // Arrange
            var client = CreateClient(Queue);

            // Act
            var result = await client.GetQueue();

            // Assert
            Assert.That(_requests.Single().RequestUri!.PathAndQuery, Does.StartWith("/api/v1/queue?page=1&pageSize=500"));
            var record = result.Single();
            Assert.That(record.AlbumId, Is.EqualTo(42));
            Assert.That(record.Sizeleft, Is.EqualTo(250));
            Assert.That(record.TrackedDownloadState, Is.EqualTo("downloading"));
            Assert.That(record.StatusMessages.Single().Messages, Is.EqualTo(new[] { "Waiting" }));
        }

        [Test]
        public async Task GetAlbumHistory_ShouldKeepTheAlbumsEventsNewestFirst()
        {
            // Arrange
            var client = CreateClient("""
                [{"id":1,"albumId":42,"artistId":7,"eventType":"grabbed","date":"2026-12-01T10:00:00Z","data":{}},
                 {"id":2,"albumId":43,"artistId":7,"eventType":"grabbed","date":"2026-12-01T11:00:00Z","data":{}},
                 {"id":3,"albumId":42,"artistId":7,"eventType":"downloadFailed","date":"2026-12-01T12:00:00Z","data":{"message":"Stalled"}}]
                """);

            // Act
            var result = await client.GetAlbumHistory(7, 42);

            // Assert
            Assert.That(_requests.Single().RequestUri!.PathAndQuery, Is.EqualTo("/api/v1/history/artist?artistId=7&albumId=42"));
            Assert.That(result.Select(x => x.Id), Is.EqualTo(new[] { 3, 1 }));
            Assert.That(result[0].Data["message"], Is.EqualTo("Stalled"));
        }

        [Test]
        public async Task GetRootFolders_ShouldReadTheDefaults()
        {
            // Arrange
            var client = CreateClient("""[{"id":1,"path":"/music","defaultQualityProfileId":2,"defaultMetadataProfileId":3}]""");

            // Act
            var result = await client.GetRootFolders();

            // Assert
            Assert.That(result.Single().Path, Is.EqualTo("/music"));
            Assert.That(result.Single().DefaultQualityProfileId, Is.EqualTo(2));
            Assert.That(result.Single().DefaultMetadataProfileId, Is.EqualTo(3));
        }

        [Test]
        public async Task GetQualityProfiles_ShouldReadTheProfiles()
        {
            // Arrange
            var client = CreateClient("""[{"id":1,"name":"Lossless"}]""");

            // Act
            var result = await client.GetQualityProfiles();

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/v1/qualityprofile"));
            Assert.That(result.Single().Name, Is.EqualTo("Lossless"));
        }

        [Test]
        public async Task GetMetadataProfiles_ShouldReadTheProfiles()
        {
            // Arrange
            var client = CreateClient("""[{"id":1,"name":"Standard"}]""");

            // Act
            var result = await client.GetMetadataProfiles();

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/v1/metadataprofile"));
            Assert.That(result.Single().Id, Is.EqualTo(1));
        }
        [Test]
        public async Task GetArtistAlbums_ShouldAskByArtistId()
        {
            // Arrange
            var client = CreateClient("""[{"id":3,"title":"Afterglow Avenue","artistId":7},{"id":4,"title":"Ember Lines","artistId":7}]""");

            // Act
            var result = await client.GetArtistAlbums(7);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("http://lidarr.test:8686/api/v1/album?artistId=7"));
            Assert.That(result.Select(x => x.Id), Is.EqualTo(new[] { 3, 4 }));
        }
    }
}
