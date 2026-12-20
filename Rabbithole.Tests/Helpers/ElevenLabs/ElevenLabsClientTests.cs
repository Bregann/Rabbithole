using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.ElevenLabs;
using Rabbithole.Domain.Helpers.Stations;
using System.Net;
using System.Text.Json;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.ElevenLabs
{
    [TestFixture]
    public class ElevenLabsClientTests
    {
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

        private ElevenLabsClient CreateClient(Func<HttpResponseMessage> respond, string apiKey = "key-1")
        {
            var handler = MockFactory.CreateHttpMessageHandler(request =>
            {
                _requests.Add((request, request.Content?.ReadAsStringAsync().Result ?? ""));
                return respond();
            });

            _httpClient = new HttpClient(handler.Object);
            var settings = new StationHostSettingsHelper(MockFactory.CreateEnvironmentalSettingHelper(new() { [EnvironmentalSettingEnum.ElevenLabsApiKey] = apiKey }).Object);
            return new ElevenLabsClient(_httpClient, settings);
        }

        [Test]
        public async Task Speak_ShouldPostTheTextAndReturnTheMp3()
        {
            // Arrange
            var audio = new byte[32_000];
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(audio) });

            // Act
            var speech = await client.Speak("Hello there", "voice 1", "eleven_v3");

            // Assert
            Assert.That(speech, Is.Not.Null);
            Assert.That(speech!.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(speech.Data, Has.Length.EqualTo(32_000));
            Assert.That(speech.DurationSeconds, Is.EqualTo(2));

            var (request, body) = _requests.Single();
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo("https://api.elevenlabs.io/v1/text-to-speech/voice%201?output_format=mp3_44100_128"));
            Assert.That(request.Headers.GetValues("xi-api-key"), Is.EqualTo(new[] { "key-1" }));

            using var json = JsonDocument.Parse(body);
            Assert.That(json.RootElement.GetProperty("text").GetString(), Is.EqualTo("Hello there"));
            Assert.That(json.RootElement.GetProperty("model_id").GetString(), Is.EqualTo("eleven_v3"));
        }

        [Test]
        public async Task Speak_WhenTheVoiceIsMissing_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.NotFound));

            // Act
            var speech = await client.Speak("Hello", "missing", "eleven_v3");

            // Assert
            Assert.That(speech, Is.Null);
        }

        [Test]
        public async Task Speak_WhenElevenLabsFails_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.Unauthorized));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Speak("Hello", "voice-1", "eleven_v3"));
        }

        [Test]
        public async Task Speak_WhenOutOfCharacters_ShouldThrowQuotaExceeded()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent("""{"detail":{"status":"quota_exceeded","message":"This request exceeds your quota."}}""")
            });

            // Act & Assert
            await Assert.ThrowsAsync<VoiceQuotaExceededException>(() => client.Speak("Hello", "voice-1", "eleven_v3"));
        }

        [Test]
        public async Task Speak_WhenThePlanDoesntCoverTheVoice_ShouldThrowRefusedWithElevenLabsReason()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.PaymentRequired)
            {
                Content = new StringContent("""{"detail":{"status":"paid_plan_required","message":"Free users cannot use library voices via the API."}}""")
            });

            // Act & Assert
            var ex = await Assert.ThrowsAsync<VoiceRefusedException>(() => client.Speak("Hello", "voice-1", "eleven_v4_turbo"));
            Assert.That(ex!.Message, Does.Contain("paid_plan_required Free users cannot use library voices via the API."));
        }

        [Test]
        public async Task GetSubscription_ShouldReturnTheCharactersUsedAndAllowed()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"tier":"starter","character_count":1234,"character_limit":30000,"next_character_count_reset_unix":1798761600}""")
            });

            // Act
            var subscription = await client.GetSubscription();

            // Assert
            Assert.That(subscription, Is.Not.Null);
            Assert.That(subscription!.CharacterCount, Is.EqualTo(1234));
            Assert.That(subscription.CharacterLimit, Is.EqualTo(30000));
            Assert.That(subscription.NextCharacterCountResetUnix, Is.EqualTo(1798761600));

            var (request, _) = _requests.Single();
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo("https://api.elevenlabs.io/v1/user/subscription"));
            Assert.That(request.Headers.GetValues("xi-api-key"), Is.EqualTo(new[] { "key-1" }));
        }

        [Test]
        public async Task GetSubscription_WhenTheKeyCantReadIt_ShouldReturnNull()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.Unauthorized));

            // Act
            var subscription = await client.GetSubscription();

            // Assert
            Assert.That(subscription, Is.Null);
        }

        [Test]
        public async Task GetSubscription_WhenElevenLabsFails_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.InternalServerError));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetSubscription());
        }

        [Test]
        public async Task GetSubscription_WhenTheBodyIsGarbage_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>") });

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetSubscription());
        }

        [Test]
        public async Task Speak_WhenItSendsNoAudio_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([]) });

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Speak("Hello", "voice-1", "eleven_v3"));
        }

        [Test]
        public async Task Speak_WithNoApiKey_ShouldThrowWithoutCallingElevenLabs()
        {
            // Arrange
            var client = CreateClient(() => new HttpResponseMessage(HttpStatusCode.OK), "");

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Speak("Hello", "voice-1", "eleven_v3"));
            Assert.That(_requests, Is.Empty);
        }

        [Test]
        public async Task Speak_WhenUnreachable_ShouldThrow()
        {
            // Arrange
            var client = CreateClient(() => throw new HttpRequestException("down"));

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => client.Speak("Hello", "voice-1", "eleven_v3"));
        }
    }
}
