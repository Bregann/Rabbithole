using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Deezer;
using System.Net;
using System.Text;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Deezer
{
    [TestFixture]
    public class DeezerClientTests
    {
        // Trimmed copies of Deezer's own replies
        private const string ArtistList = """
            {"data":[{"id":4101,"name":"Cinder Coast","picture_medium":"https://img.test/m.jpg","picture_big":"https://img.test/b.jpg","nb_album":4,"nb_fan":12000}],"total":1}
            """;

        private const string Track = """
            {"id":9001,"title":"Afterglow","duration":214,"preview":"https://cdn.test/preview.mp3?hdnea=x","rank":500000,
             "artist":{"id":4101,"name":"Cinder Coast"},"album":{"id":77,"title":"Afterglow Avenue","cover_medium":"https://img.test/c.jpg"}}
            """;

        private const string NoData = """{"error":{"type":"DataException","message":"no data","code":800}}""";

        private HttpClient _httpClient = null!;
        private List<HttpRequestMessage> _requests = null!;

        private static readonly Dictionary<EnvironmentalSettingEnum, string> _settings = new()
        {
            { EnvironmentalSettingEnum.DeezerUrl, "https://deezer.test/" }
        };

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

        private DeezerClient CreateClient(Func<HttpRequestMessage, HttpResponseMessage> respond, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            var handler = MockFactory.CreateHttpMessageHandler(request =>
            {
                _requests.Add(request);
                return respond(request);
            });

            _httpClient = new HttpClient(handler.Object);
            return new DeezerClient(_httpClient, MockFactory.CreateEnvironmentalSettingHelper(settings ?? _settings).Object);
        }

        private DeezerClient CreateClient(string body, HttpStatusCode statusCode = HttpStatusCode.OK, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            return CreateClient(_ => Json(body, statusCode), settings);
        }

        private static HttpResponseMessage Json(string body, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            return new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }

        [Test]
        public void IsConfigured_WithoutTheSetting_ShouldBeFalse()
        {
            // Arrange
            var client = CreateClient(ArtistList, settings: []);

            // Assert
            Assert.That(client.IsConfigured, Is.False);
        }

        [Test]
        public async Task SearchArtists_WhenNotConfigured_ShouldThrowInvalidOperation()
        {
            // Arrange
            var client = CreateClient(ArtistList, settings: []);

            // Act / Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.SearchArtists("Cinder", 5));
        }

        [Test]
        public async Task SearchArtists_ShouldEscapeTheNameAndReadSnakeCase()
        {
            // Arrange
            var client = CreateClient(ArtistList);

            // Act
            var result = await client.SearchArtists("Harbour & Hill", 5);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://deezer.test/search/artist?q=Harbour%20%26%20Hill&limit=5"));
            var artist = result.Single();
            Assert.That(artist.Id, Is.EqualTo(4101));
            Assert.That(artist.PictureMedium, Is.EqualTo("https://img.test/m.jpg"));
            Assert.That(artist.NbFan, Is.EqualTo(12000));
        }

        [Test]
        public async Task GetArtist_ShouldReadTheArtist()
        {
            // Arrange
            var client = CreateClient("""{"id":4101,"name":"Cinder Coast","nb_fan":12000}""");

            // Act
            var result = await client.GetArtist(4101);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/artist/4101"));
            Assert.That(result!.Name, Is.EqualTo("Cinder Coast"));
        }

        [Test]
        public async Task GetArtist_WhenDeezerHasNoSuchArtist_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(NoData);

            // Act
            var result = await client.GetArtist(1);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetArtist_WhenRateLimited_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("""{"error":{"type":"Exception","message":"Quota limit exceeded","code":4}}""");

            // Act / Assert
            var ex = await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetArtist(4101));
            Assert.That(ex!.Message, Is.EqualTo("Deezer artist returned error 4"));
        }

        [Test]
        public async Task GetArtist_WhenDeezerFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("", HttpStatusCode.BadGateway);

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetArtist(4101));
        }

        [Test]
        public async Task GetArtist_WhenTheReplyIsNotJson_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("<html></html>");

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetArtist(4101));
        }

        [Test]
        public async Task GetRelatedArtists_ShouldAskWithTheLimit()
        {
            // Arrange
            var client = CreateClient(ArtistList);

            // Act
            var result = await client.GetRelatedArtists(4100, 12);

            // Assert
            Assert.That(_requests.Single().RequestUri!.PathAndQuery, Is.EqualTo("/artist/4100/related?limit=12"));
            Assert.That(result!.Single().Name, Is.EqualTo("Cinder Coast"));
        }

        [Test]
        public async Task GetRelatedArtists_WhenDeezerHasNoSuchArtist_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(NoData);

            // Act
            var result = await client.GetRelatedArtists(1, 12);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetTopTracks_ShouldReadTheTracks()
        {
            // Arrange
            var client = CreateClient($$"""{"data":[{{Track}}]}""");

            // Act
            var result = await client.GetTopTracks(4101, 8);

            // Assert
            Assert.That(_requests.Single().RequestUri!.PathAndQuery, Is.EqualTo("/artist/4101/top?limit=8"));
            var track = result!.Single();
            Assert.That(track.Title, Is.EqualTo("Afterglow"));
            Assert.That(track.Duration, Is.EqualTo(214));
            Assert.That(track.Album!.CoverMedium, Is.EqualTo("https://img.test/c.jpg"));
        }

        [Test]
        public async Task GetPreview_ShouldFetchTheTrackThenStreamItsFreshPreview()
        {
            // Arrange
            var client = CreateClient(request => request.RequestUri!.Host == "cdn.test"
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) { Headers = { { "Content-Type", "audio/mpeg" } } } }
                : Json(Track));

            // Act
            var result = await client.GetPreview(9001);

            // Assert
            Assert.That(_requests.Select(x => x.RequestUri!.AbsoluteUri), Is.EqualTo(new[] { "https://deezer.test/track/9001", "https://cdn.test/preview.mp3?hdnea=x" }));
            Assert.That(result, Is.Not.Null);
            await using var content = result!.Content;
            using var copy = new MemoryStream();
            await content.CopyToAsync(copy);
            Assert.That(copy.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(result.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.ContentLength, Is.EqualTo(3));
        }

        [Test]
        public async Task GetPreview_WhenTheTrackHasNoPreview_ShouldReturnNullWithoutFetchingAudio()
        {
            // Arrange
            var client = CreateClient("""{"id":9001,"title":"Afterglow","preview":""}""");

            // Act
            var result = await client.GetPreview(9001);

            // Assert
            Assert.That(result, Is.Null);
            Assert.That(_requests, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task GetPreview_WhenTheTrackIsMissing_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(NoData);

            // Act
            var result = await client.GetPreview(1);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetPreview_WhenThePreviewLinkHasExpired_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(request => request.RequestUri!.Host == "cdn.test" ? new HttpResponseMessage(HttpStatusCode.Forbidden) : Json(Track));

            // Act
            var result = await client.GetPreview(9001);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetPreview_WhenTheAudioFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(request => request.RequestUri!.Host == "cdn.test" ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Json(Track));

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetPreview(9001));
        }
        [Test]
        public async Task SearchTracks_ShouldUseTheAdvancedSearchAndReadTheAlbum()
        {
            // Arrange
            var client = CreateClient("""{"data":[{"id":1,"title":"Night Bus","artist":{"id":3,"name":"Harbour & Hill"},"album":{"id":2,"title":"Afterglow"}}]}""");

            // Act
            var result = await client.SearchTracks("Harbour & Hill", "Night \"Bus\"", 5);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://deezer.test/search/track?q=artist%3A%22Harbour%20%26%20Hill%22%20track%3A%22Night%20Bus%22&limit=5"));
            Assert.That(result.Single().Album!.Title, Is.EqualTo("Afterglow"));
        }
    }
}
