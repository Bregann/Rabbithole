using Moq;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Lrclib;
using System.Net;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Lrclib
{
    [TestFixture]
    public class LrclibClientTests
    {
        // The shape of a real /api/get reply, with the lyrics cut down
        private const string Track = """
            {"id":3396226,"name":"Harbour Lights","trackName":"Harbour Lights","artistName":"The Lowlands","albumName":"Paper Moons",
             "duration":201.0,"instrumental":false,"plainLyrics":"First line\nSecond line","syncedLyrics":"[00:01.20] First line\n[00:05.40] Second line"}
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

        private LrclibClient CreateClient(Mock<HttpMessageHandler> handler, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            _httpClient = new HttpClient(handler.Object);
            var settingHelper = MockFactory.CreateEnvironmentalSettingHelper(settings ?? new() { { EnvironmentalSettingEnum.LrclibUrl, "https://lrclib.test/" } });
            return new LrclibClient(_httpClient, settingHelper.Object);
        }

        private LrclibClient CreateClient(string body, HttpStatusCode statusCode = HttpStatusCode.OK, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            return CreateClient(MockFactory.CreateHttpMessageHandler(body, statusCode: statusCode, requests: _requests), settings);
        }

        [Test]
        public async Task GetLyrics_ShouldAskForTheSongAndReadTheLyrics()
        {
            // Arrange
            var client = CreateClient(Track);

            // Act
            var result = await client.GetLyrics("The Lowlands", "Harbour Lights & Co", "Paper Moons", 201);

            // Assert
            var request = _requests.Single();
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo(
                "https://lrclib.test/api/get?artist_name=The%20Lowlands&track_name=Harbour%20Lights%20%26%20Co&album_name=Paper%20Moons&duration=201"));
            Assert.That(request.Headers.UserAgent.ToString(), Does.StartWith("Rabbithole"));
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Instrumental, Is.False);
            Assert.That(result.SyncedLyrics, Does.StartWith("[00:01.20] First line"));
            Assert.That(result.PlainLyrics, Does.StartWith("First line"));
        }

        [Test]
        public async Task GetLyrics_WhenLrclibIsNotSetUp_ShouldReturnNullWithoutAsking()
        {
            // Arrange
            var client = CreateClient(Track, settings: []);

            // Act
            var result = await client.GetLyrics("The Lowlands", "Harbour Lights", "Paper Moons", 201);

            // Assert
            Assert.That(result, Is.Null);
            Assert.That(_requests, Is.Empty);
        }

        [Test]
        public async Task GetLyrics_WhenTheUrlIsBlank_ShouldReturnNullWithoutAsking()
        {
            // Arrange
            var client = CreateClient(Track, settings: new() { { EnvironmentalSettingEnum.LrclibUrl, "" } });

            // Act
            var result = await client.GetLyrics("The Lowlands", "Harbour Lights", "Paper Moons", 201);

            // Assert
            Assert.That(result, Is.Null);
            Assert.That(_requests, Is.Empty);
        }

        [Test]
        public async Task GetLyrics_WhenLrclibDoesNotKnowTheSong_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient("""{"code":404,"name":"TrackNotFound","message":"Failed to find specified track"}""", HttpStatusCode.NotFound);

            // Act
            var result = await client.GetLyrics("Nobody", "Nothing", "Nowhere", 100);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetLyrics_WhenLrclibFails_ShouldThrow()
        {
            // Arrange
            var client = CreateClient("Bad gateway", HttpStatusCode.BadGateway);
            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetLyrics("The Lowlands", "Harbour Lights", "Paper Moons", 201));
        }

        [Test]
        public async Task GetLyrics_WhenTheReplyIsNotJson_ShouldThrow()
        {
            // Arrange
            var client = CreateClient("<html>maintenance</html>");
            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetLyrics("The Lowlands", "Harbour Lights", "Paper Moons", 201));
        }

        [Test]
        public async Task GetLyrics_WhenLrclibIsUnreachable_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(_ => throw new HttpRequestException("No route to host")));
            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetLyrics("The Lowlands", "Harbour Lights", "Paper Moons", 201));
        }
    }
}
