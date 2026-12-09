using Moq;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Podcasts;
using System.Net;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Podcasts
{
    [TestFixture]
    public class ITunesPodcastSearchClientTests
    {
        // The shape of a real /search reply (Apple sends it as text/javascript)
        private const string Results = """
            {"resultCount":2,"results":[
              {"wrapperType":"track","kind":"podcast","collectionId":101,"collectionName":"Signal & Noise","artistName":"Kestrel & Vine",
               "feedUrl":"https://feeds.example.com/signal.xml","artworkUrl100":"https://is1.example.com/100.jpg","artworkUrl600":"https://is1.example.com/600.jpg"},
              {"wrapperType":"track","kind":"podcast","collectionId":102,"collectionName":"No Feed","artistName":"Someone"}
            ]}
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

        private ITunesPodcastSearchClient CreateClient(Mock<HttpMessageHandler> handler, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            _httpClient = new HttpClient(handler.Object);
            var settingHelper = MockFactory.CreateEnvironmentalSettingHelper(settings ?? new() { { EnvironmentalSettingEnum.PodcastSearchUrl, "https://itunes.example.com/" } });
            return new ITunesPodcastSearchClient(_httpClient, settingHelper.Object);
        }

        [Test]
        public async Task Search_ShouldAskTheDirectoryForPodcastsAndReadTheResults()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(Results, "text/javascript", requests: _requests));

            // Act
            var results = await client.Search("signal & noise", 25);

            // Assert
            Assert.That(_requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo("https://itunes.example.com/search?media=podcast&entity=podcast&limit=25&term=signal%20%26%20noise"));
            Assert.That(results, Has.Length.EqualTo(2));
            Assert.That(results![0].CollectionName, Is.EqualTo("Signal & Noise"));
            Assert.That(results[0].FeedUrl, Is.EqualTo("https://feeds.example.com/signal.xml"));
            Assert.That(results[0].ArtworkUrl600, Is.EqualTo("https://is1.example.com/600.jpg"));
            Assert.That(results[1].FeedUrl, Is.Null);
        }

        [Test]
        public async Task Search_WhenTheSettingIsMissing_ShouldBeOffAndAskNothing()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(Results, requests: _requests), []);

            // Act
            var results = await client.Search("anything", 25);

            // Assert
            Assert.That(client.IsEnabled, Is.False);
            Assert.That(results, Is.Null);
            Assert.That(_requests, Is.Empty);
        }

        [Test]
        public void IsEnabled_WhenTheSettingIsThere_ShouldBeTrue()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(Results));

            // Act & Assert
            Assert.That(client.IsEnabled, Is.True);
        }

        [Test]
        public async Task Search_WhenTheDirectoryFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler(HttpStatusCode.ServiceUnavailable));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Search("anything", 25));
        }

        [Test]
        public async Task Search_WhenTheReplyIsntJson_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(MockFactory.CreateHttpMessageHandler("<html>maintenance</html>", "text/html"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Search("anything", 25));
        }
    }
}
