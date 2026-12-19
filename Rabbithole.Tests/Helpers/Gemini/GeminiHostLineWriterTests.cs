using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Gemini;
using Rabbithole.Domain.Helpers.Stations;
using System.Net;
using System.Text;
using System.Text.Json;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Gemini
{
    [TestFixture]
    public class GeminiHostLineWriterTests
    {
        private static readonly HostLinePrompt _prompt = new() { SystemPrompt = "You are Dougie", UserPrompt = "Say hello" };

        private HttpClient _httpClient = null!;
        private List<(HttpRequestMessage Request, string Body)> _requests = null!;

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

        private GeminiHostLineWriter CreateWriter(string body, HttpStatusCode statusCode = HttpStatusCode.OK, Dictionary<EnvironmentalSettingEnum, string>? settings = null)
        {
            var handler = MockFactory.CreateHttpMessageHandler(request =>
            {
                _requests.Add((request, request.Content!.ReadAsStringAsync().Result));
                return new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            });

            _httpClient = new HttpClient(handler.Object);
            var helper = MockFactory.CreateEnvironmentalSettingHelper(settings ?? new() { [EnvironmentalSettingEnum.GeminiApiKey] = "key-1" });
            return new GeminiHostLineWriter(_httpClient, new StationHostSettingsHelper(helper.Object));
        }

        [Test]
        public async Task WriteLine_ShouldSendThePromptAndReturnTheAnswerWithoutItsThoughts()
        {
            // Arrange
            var writer = CreateWriter("""
                {"candidates":[{"content":{"role":"model","parts":[{"text":"Thinking...","thought":true},{"text":"Hello, burrow!"}]},"finishReason":"STOP"}]}
                """);

            // Act
            var line = await writer.WriteLine(_prompt);

            // Assert
            Assert.That(line, Is.EqualTo("Hello, burrow!"));

            var (request, body) = _requests.Single();
            Assert.That(request.RequestUri!.ToString(), Is.EqualTo("https://generativelanguage.googleapis.com/v1beta/models/gemini-flash-latest:generateContent"));
            Assert.That(request.Headers.GetValues("x-goog-api-key"), Is.EqualTo(new[] { "key-1" }));

            using var json = JsonDocument.Parse(body);
            Assert.That(json.RootElement.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString(), Is.EqualTo("You are Dougie"));
            Assert.That(json.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString(), Is.EqualTo("Say hello"));
        }

        [Test]
        public async Task WriteLine_ShouldUseTheModelSetting()
        {
            // Arrange
            var writer = CreateWriter("""{"candidates":[{"content":{"parts":[{"text":"Hi"}]}}]}""", settings: new()
            {
                [EnvironmentalSettingEnum.GeminiApiKey] = "key-1",
                [EnvironmentalSettingEnum.GeminiModel] = "gemini-test"
            });

            // Act
            await writer.WriteLine(_prompt);

            // Assert
            Assert.That(_requests.Single().Request.RequestUri!.AbsolutePath, Does.EndWith("/models/gemini-test:generateContent"));
        }

        [TestCase("""{"promptFeedback":{"blockReason":"SAFETY"}}""")]
        [TestCase("""{"candidates":[{"finishReason":"SAFETY"}]}""")]
        [TestCase("""{"candidates":[]}""")]
        public async Task WriteLine_WhenBlockedOrEmpty_ShouldReturnNull(string body)
        {
            // Arrange
            var writer = CreateWriter(body);

            // Act
            var line = await writer.WriteLine(_prompt);

            // Assert
            Assert.That(line, Is.Null);
        }

        [Test]
        public async Task WriteLine_WhenGeminiFails_ShouldThrow()
        {
            // Arrange
            var writer = CreateWriter("""{"error":{"code":403}}""", HttpStatusCode.Forbidden);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => writer.WriteLine(_prompt));
        }

        [Test]
        public async Task WriteLine_WhenTheAnswerIsntJson_ShouldThrow()
        {
            // Arrange
            var writer = CreateWriter("<html>");

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => writer.WriteLine(_prompt));
        }

        [Test]
        public async Task WriteLine_WithNoApiKey_ShouldThrowWithoutCallingGemini()
        {
            // Arrange
            var writer = CreateWriter("{}", settings: []);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => writer.WriteLine(_prompt));
            Assert.That(_requests, Is.Empty);
        }
    }
}
