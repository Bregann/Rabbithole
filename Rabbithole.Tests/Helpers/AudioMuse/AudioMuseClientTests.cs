using Moq;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.AudioMuse;
using System.Net;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.AudioMuse
{
    [TestFixture]
    public class AudioMuseClientTests
    {
        // A trimmed copy of a real /api/similar_tracks reply
        private const string SimilarTracks = """
            [{"item_id":"al-7-tr-4","title":"Sea Glass","author":"Ada Wren","album":"Glass Harbour","distance":0.1182},
             {"item_id":"al-2-tr-1","title":"Tidewater","author":"Marlow Pike","album":"unknown","distance":0.1407}]
            """;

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

        private AudioMuseClient CreateClient(Mock<HttpMessageHandler> handler, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            _httpClient = new HttpClient(handler.Object);
            var settingHelper = MockFactory.CreateEnvironmentalSettingHelper(settings ?? new() { { EnvironmentalSettingEnum.AudioMuseUrl, "http://audiomuse.test:8000/" } });
            return new AudioMuseClient(_httpClient, settingHelper.Object);
        }

        private AudioMuseClient CreateClient(string body, HttpStatusCode statusCode = HttpStatusCode.OK, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            return CreateClient(MockFactory.CreateHttpMessageHandler(body, statusCode: statusCode, requests: _requests), settings);
        }

        [Test]
        public async Task GetSimilarTracks_ShouldAskForTheSongAndReadTheTracks()
        {
            // Arrange
            var client = CreateClient(SimilarTracks);

            // Act
            var result = await client.GetSimilarTracks("al-1-tr-1", 25);

            // Assert
            var request = _requests.Single();
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo("http://audiomuse.test:8000/api/similar_tracks?item_id=al-1-tr-1&n=25"));
            Assert.That(request.Headers.Authorization, Is.Null);
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Select(x => x.ItemId), Is.EqualTo(new[] { "al-7-tr-4", "al-2-tr-1" }));
            Assert.That(result![0].Title, Is.EqualTo("Sea Glass"));
            Assert.That(result[0].Author, Is.EqualTo("Ada Wren"));
            Assert.That(result[0].Distance, Is.EqualTo(0.1182));
        }

        [Test]
        public async Task GetSimilarTracks_WithApiToken_ShouldSendItAsBearer()
        {
            // Arrange
            var client = CreateClient(SimilarTracks, settings: new()
            {
                { EnvironmentalSettingEnum.AudioMuseUrl, "http://audiomuse.test:8000" },
                { EnvironmentalSettingEnum.AudioMuseApiToken, "secret-token" }
            });

            // Act
            await client.GetSimilarTracks("al-1-tr-1", 25);

            // Assert
            var authorization = _requests.Single().Headers.Authorization;
            Assert.That(authorization?.Scheme, Is.EqualTo("Bearer"));
            Assert.That(authorization?.Parameter, Is.EqualTo("secret-token"));
        }

        [TestCase("")]
        [TestCase(null)]
        public async Task GetSimilarTracks_WhenNotSetUp_ShouldReturnNullWithoutSendingAnything(string? audioMuseUrl)
        {
            // Arrange
            var client = CreateClient(SimilarTracks, settings: audioMuseUrl == null ? [] : new() { { EnvironmentalSettingEnum.AudioMuseUrl, audioMuseUrl } });

            // Act
            var result = await client.GetSimilarTracks("al-1-tr-1", 25);

            // Assert
            Assert.That(result, Is.Null);
            Assert.That(_requests, Is.Empty);
        }

        [Test]
        public async Task GetSimilarTracks_WhenSongNotAnalysed_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient("""{"error":"Target track not found in index or no similar tracks found."}""", HttpStatusCode.NotFound);

            // Act
            var result = await client.GetSimilarTracks("new-song", 25);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetSimilarTracks_WhenTokenIsWrong_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("""{"error":"Unauthorized"}""", HttpStatusCode.Unauthorized);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetSimilarTracks("al-1-tr-1", 25));
        }

        [Test]
        public async Task GetSimilarTracks_WhenReplyIsNotJson_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler("<html>Bad gateway</html>", "text/html"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetSimilarTracks("al-1-tr-1", 25));
        }

        [Test]
        public async Task GetSimilarTracks_WhenUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(_ => throw new HttpRequestException("No route to host")));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetSimilarTracks("al-1-tr-1", 25));
        }
    }
}
