using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Anthropic;
using Rabbithole.Domain.Helpers.Stations;
using System.Net;
using System.Text;
using System.Text.Json;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Anthropic
{
    [TestFixture]
    public class ClaudeHostLineWriterTests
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

        private static string Message(string stopReason, string text) => $$$"""
            {"id":"msg_1","type":"message","role":"assistant","model":"claude-haiku-5-5",
             "content":[{"type":"text","text":"{{{text}}}"}],"stop_reason":"{{{stopReason}}}","stop_sequence":null,
             "usage":{"input_tokens":12,"output_tokens":8}}
            """;

        private ClaudeHostLineWriter CreateWriter(string body, HttpStatusCode statusCode = HttpStatusCode.OK, string apiKey = "key-1")
        {
            var handler = MockFactory.CreateHttpMessageHandler(request =>
            {
                _requests.Add((request, request.Content!.ReadAsStringAsync().Result));
                return new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            });

            _httpClient = new HttpClient(handler.Object);
            var helper = MockFactory.CreateEnvironmentalSettingHelper(new() { [EnvironmentalSettingEnum.AnthropicApiKey] = apiKey });
            return new ClaudeHostLineWriter(_httpClient, new StationHostSettingsHelper(helper.Object));
        }

        [Test]
        public async Task WriteLine_ShouldAskClaudeHaikuAndReturnTheText()
        {
            // Arrange
            var writer = CreateWriter(Message("end_turn", "Hello, burrow!"));

            // Act
            var line = await writer.WriteLine(_prompt);

            // Assert
            Assert.That(line, Is.EqualTo("Hello, burrow!"));

            var (request, body) = _requests.Single();
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/v1/messages"));
            Assert.That(request.Headers.Authorization?.ToString(), Is.EqualTo("Bearer key-1"));

            using var json = JsonDocument.Parse(body);
            Assert.That(json.RootElement.GetProperty("model").GetString(), Is.EqualTo("claude-haiku-5-5"));
            Assert.That(json.RootElement.GetProperty("system").GetString(), Is.EqualTo("You are Dougie"));
            Assert.That(json.RootElement.GetProperty("output_config").GetProperty("effort").GetString(), Is.EqualTo("low"));
            Assert.That(json.RootElement.GetProperty("messages")[0].GetProperty("content").GetString(), Is.EqualTo("Say hello"));
        }

        [Test]
        public async Task WriteLine_WhenClaudeDeclines_ShouldReturnNull()
        {
            // Arrange
            var writer = CreateWriter(Message("refusal", ""));

            // Act
            var line = await writer.WriteLine(_prompt);

            // Assert
            Assert.That(line, Is.Null);
        }

        [Test]
        public async Task WriteLine_WhenTheKeyIsRejected_ShouldThrow()
        {
            // Arrange
            var writer = CreateWriter("""{"type":"error","error":{"type":"authentication_error","message":"invalid x-api-key"}}""", HttpStatusCode.Unauthorized);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => writer.WriteLine(_prompt));
        }

        [Test]
        public async Task WriteLine_WithNoApiKey_ShouldThrowWithoutCallingClaude()
        {
            // Arrange
            var writer = CreateWriter(Message("end_turn", "Hi"), apiKey: "");

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => writer.WriteLine(_prompt));
            Assert.That(_requests, Is.Empty);
        }
    }
}
