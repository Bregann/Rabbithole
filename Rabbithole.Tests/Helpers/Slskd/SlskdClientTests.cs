using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Slskd;
using System.Net;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Slskd
{
    [TestFixture]
    public class SlskdClientTests
    {
        // A trimmed copy of slskd 0.26's GET /api/v0/application reply
        private const string Connected = """
            {"version":{"full":"0.26.2.0","current":"0.26.2.0"},
             "server":{"address":"vps.slsknet.org","ipEndPoint":"208.76.170.59:2271","state":"Connected, LoggedIn",
             "isConnected":true,"isConnecting":false,"isLoggedIn":true,"isLoggingIn":false,"isTransitioning":false}}
            """;

        private HttpClient _httpClient = null!;
        private List<HttpRequestMessage> _requests = null!;

        private static readonly Dictionary<EnvironmentalSettingEnum, string> _settings = new()
        {
            { EnvironmentalSettingEnum.SlskdUrl, "http://slskd.test:5030/" },
            { EnvironmentalSettingEnum.SlskdApiKey, "slskd-key" }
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

        private SlskdClient CreateClient(string body, HttpStatusCode statusCode = HttpStatusCode.OK, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            _httpClient = new HttpClient(MockFactory.CreateHttpMessageHandler(body, statusCode: statusCode, requests: _requests).Object);
            return new SlskdClient(_httpClient, MockFactory.CreateEnvironmentalSettingHelper(settings ?? _settings).Object);
        }

        [Test]
        public void IsConfigured_WithUrlAndKey_ShouldBeTrue()
        {
            // Arrange
            var client = CreateClient(Connected);

            // Assert
            Assert.That(client.IsConfigured, Is.True);
        }

        [Test]
        public void IsConfigured_WithoutSettings_ShouldBeFalse()
        {
            // Arrange
            var client = CreateClient(Connected, settings: []);

            // Assert
            Assert.That(client.IsConfigured, Is.False);
        }

        [Test]
        public async Task GetServerState_ShouldSendTheKeyAndReadTheState()
        {
            // Arrange
            var client = CreateClient(Connected);

            // Act
            var result = await client.GetServerState();

            // Assert
            var request = _requests.Single();
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo("http://slskd.test:5030/api/v0/application"));
            Assert.That(request.Headers.GetValues("X-API-Key").Single(), Is.EqualTo("slskd-key"));
            Assert.That(result.Address, Is.EqualTo("vps.slsknet.org"));
            Assert.That(result.IsConnected, Is.True);
            Assert.That(result.IsLoggedIn, Is.True);
            Assert.That(result.IsTransitioning, Is.False);
        }

        [Test]
        public async Task GetServerState_WhenNotConfigured_ShouldThrowInvalidOperation()
        {
            // Arrange
            var client = CreateClient(Connected, settings: []);

            // Act / Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetServerState());
        }

        [Test]
        public async Task GetServerState_WhenTheKeyIsWrong_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("", HttpStatusCode.Unauthorized);

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetServerState());
        }

        [Test]
        public async Task GetServerState_WhenTheReplyHasNoServer_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("""{"version":{"full":"0.26.2.0"}}""");

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetServerState());
        }

        [Test]
        public async Task GetServerState_WhenTheReplyIsNotJson_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("<html></html>");

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetServerState());
        }

        [Test]
        public async Task GetServerState_WhenUnreachable_ShouldThrowExternalServiceException()
        {
            // Arrange
            _httpClient = new HttpClient(MockFactory.CreateHttpMessageHandler(_ => throw new HttpRequestException("refused")).Object);
            var client = new SlskdClient(_httpClient, MockFactory.CreateEnvironmentalSettingHelper(_settings).Object);

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetServerState());
        }

        [TestCase(HttpStatusCode.OK)]
        [TestCase(HttpStatusCode.ResetContent)]
        public async Task Connect_WhenSlskdAccepts_ShouldPutAndReturnTrue(HttpStatusCode statusCode)
        {
            // Arrange
            var client = CreateClient("", statusCode);

            // Act
            var result = await client.Connect();

            // Assert
            Assert.That(result, Is.True);
            Assert.That(_requests.Single().Method, Is.EqualTo(HttpMethod.Put));
            Assert.That(_requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/v0/server"));
        }

        [Test]
        public async Task Connect_WhenTheKeyIsReadOnly_ShouldReturnFalse()
        {
            // Arrange
            var client = CreateClient("", HttpStatusCode.Forbidden);

            // Act
            var result = await client.Connect();

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task Connect_WhenSlskdFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient("boom", HttpStatusCode.InternalServerError);

            // Act / Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Connect());
        }
    }
}
