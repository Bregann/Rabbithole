using Moq;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Podcasts;
using System.Net;
using System.Net.Http.Headers;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Podcasts
{
    [TestFixture]
    public class PodcastMediaClientTests
    {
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

        private PodcastMediaClient CreateClient(Func<HttpRequestMessage, HttpResponseMessage> respond)
        {
            _httpClient = new HttpClient(MockFactory.CreateHttpMessageHandler(request =>
            {
                _requests.Add(request);
                return respond(request);
            }).Object);

            return new PodcastMediaClient(_httpClient);
        }

        [Test]
        public async Task GetAudio_ShouldPassTheRangeOnAndTheHostsAnswerBack()
        {
            // Arrange
            var client = CreateClient(_ =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = new ByteArrayContent([1, 2, 3]) };
                response.Content.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
                response.Content.Headers.ContentRange = new ContentRangeHeaderValue(100, 102, 1000);
                response.Headers.AcceptRanges.Add("bytes");
                return response;
            });

            // Act
            var file = await client.GetAudio("https://cdn.example.com/1.mp3", "bytes=100-");

            // Assert
            Assert.That(_requests.Single().Headers.GetValues("Range").Single(), Is.EqualTo("bytes=100-"));
            Assert.That(file, Is.Not.Null);
            Assert.That(file!.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(file.ContentLength, Is.EqualTo(3));
            Assert.That(file.ContentRange, Is.EqualTo("bytes 100-102/1000"));
            Assert.That(file.IsPartial, Is.True);
            Assert.That(file.AcceptsRanges, Is.True);
            await file.Content.DisposeAsync();
        }

        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.Gone)]
        public async Task GetAudio_WhenTheFileIsGone_ShouldReturnNull(HttpStatusCode statusCode)
        {
            // Arrange
            var client = CreateClient(_ => new HttpResponseMessage(statusCode));

            // Act
            var file = await client.GetAudio("https://cdn.example.com/1.mp3", null);

            // Assert
            Assert.That(file, Is.Null);
        }

        [Test]
        public async Task GetAudio_WhenTheHostFails_ShouldThrowExternalServiceException()
        {
            // Arrange
            var client = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetAudio("https://cdn.example.com/1.mp3", null));
        }

        [Test]
        public async Task GetImage_ShouldDownloadTheArtwork()
        {
            // Arrange
            var client = CreateClient(_ =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([9, 8, 7]) };
                response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                return response;
            });

            // Act
            var image = await client.GetImage("https://cdn.example.com/art.png");

            // Assert
            Assert.That(image?.Data, Is.EqualTo(new byte[] { 9, 8, 7 }));
            Assert.That(image!.ContentType, Is.EqualTo("image/png"));
        }

        [Test]
        public async Task GetImage_WhenTheArtworkIsTooBig_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(_ =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1]) };
                response.Content.Headers.ContentLength = 50L * 1024 * 1024;
                return response;
            });

            // Act
            var image = await client.GetImage("https://cdn.example.com/huge.png");

            // Assert
            Assert.That(image, Is.Null);
        }

        [Test]
        public async Task GetImage_WhenTheArtworkIsMissing_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

            // Act
            var image = await client.GetImage("https://cdn.example.com/art.png");

            // Assert
            Assert.That(image, Is.Null);
        }
    }
}
