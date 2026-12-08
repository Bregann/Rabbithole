using Moq;
using Moq.Protected;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Podcasts;
using System.Net;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Podcasts
{
    [TestFixture]
    public class PodcastFeedClientTests
    {
        private const string Feed = """
            <rss><channel><title>Kitchen Table</title>
            <item><title>Soup</title><guid>kt-1</guid><enclosure url="https://cdn.example.com/1.mp3" type="audio/mpeg"/></item>
            </channel></rss>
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

        private PodcastFeedClient CreateClient(Mock<HttpMessageHandler> handler)
        {
            _httpClient = new HttpClient(handler.Object);
            return new PodcastFeedClient(_httpClient, new PodcastFeedParser());
        }

        [Test]
        public async Task GetFeed_ShouldFetchAndReadTheFeed()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(Feed, "application/rss+xml", requests: _requests));

            // Act
            var feed = await client.GetFeed("https://feeds.example.com/kitchen.xml");

            // Assert
            Assert.That(feed?.Title, Is.EqualTo("Kitchen Table"));
            Assert.That(feed!.Episodes, Has.Length.EqualTo(1));
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://feeds.example.com/kitchen.xml"));
            Assert.That(_requests.Single().Headers.UserAgent.ToString(), Does.StartWith("Rabbithole"));
        }

        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.Gone)]
        [TestCase(HttpStatusCode.Forbidden)]
        public async Task GetFeed_WhenThereIsNoFeedThere_ShouldReturnNull(HttpStatusCode statusCode)
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler("nope", "text/plain", statusCode));

            // Act
            var feed = await client.GetFeed("https://feeds.example.com/missing.xml");

            // Assert
            Assert.That(feed, Is.Null);
        }

        [Test]
        public async Task GetFeed_WhenThePageIsntAFeed_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler("<html><body>A blog</body></html>", "text/html"));

            // Act
            var feed = await client.GetFeed("https://blog.example.com/");

            // Assert
            Assert.That(feed, Is.Null);
        }

        [Test]
        public async Task GetFeed_WhenTheHostFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(HttpStatusCode.BadGateway));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetFeed("https://feeds.example.com/kitchen.xml"));
        }

        [Test]
        public async Task GetFeed_WhenTheHostCantBeReached_ShouldThrowExternalServiceException()
        {
            // Arrange
            var handler = new Mock<HttpMessageHandler>();
            handler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new HttpRequestException("No such host"));
            var client = CreateClient(handler);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetFeed("https://feeds.example.com/kitchen.xml"));
            Assert.That(ex!.Message, Is.EqualTo("Could not reach feeds.example.com"));
        }
    }
}
