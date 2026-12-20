using Moq;
using Rabbithole.Domain.DTOs.ElevenLabs;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Stations;
using Rabbithole.Domain.Interfaces.Helpers.ElevenLabs;
using Rabbithole.Domain.Services.Stations;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Stations
{
    [TestFixture]
    public class StationVoiceServiceIntegrationTests
    {
        private static readonly DateTime _now = new(2026, 12, 19, 9, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime _resetsAt = new(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc);

        private Mock<IElevenLabsClient> _elevenLabs = null!;
        private StationVoicePauseHelper _pause = null!;
        private StationVoiceService _service = null!;

        [SetUp]
        public void SetUp()
        {
            _elevenLabs = new Mock<IElevenLabsClient>();
            _pause = new StationVoicePauseHelper();

            var settings = new StationHostSettingsHelper(MockFactory.CreateEnvironmentalSettingHelper(new()
            {
                [EnvironmentalSettingEnum.ElevenLabsModelId] = "eleven_v3"
            }).Object);

            _service = new StationVoiceService(_elevenLabs.Object, _pause, new StationVoiceGateHelper(), settings, MockFactory.CreateTimeProvider(_now).Object);
        }

        private void Subscription(long used, long? limit, DateTime? resetsAt = null)
        {
            _elevenLabs.Setup(x => x.GetSubscription()).ReturnsAsync(new ElevenLabsSubscription
            {
                CharacterCount = used,
                CharacterLimit = limit,
                NextCharacterCountResetUnix = resetsAt == null ? null : new DateTimeOffset(resetsAt.Value).ToUnixTimeSeconds()
            });
        }

        [Test]
        public async Task CanSpeak_WithCharactersLeft_ShouldReturnTrue()
        {
            // Arrange
            Subscription(10_000, 30_000, _resetsAt);

            // Act
            var canSpeak = await _service.CanSpeak();

            // Assert
            Assert.That(canSpeak, Is.True);
            Assert.That(_pause.IsPaused(_now), Is.False);
        }

        [Test]
        public async Task CanSpeak_WithNoLimit_ShouldReturnTrue()
        {
            // Arrange
            Subscription(10_000_000, null);

            // Act
            var canSpeak = await _service.CanSpeak();

            // Assert
            Assert.That(canSpeak, Is.True);
        }

        [Test]
        public async Task CanSpeak_WhenTheCharactersAreNearlyGone_ShouldRestTheVoiceUntilTheyReset()
        {
            // Arrange
            Subscription(29_800, 30_000, _resetsAt);

            // Act
            var canSpeak = await _service.CanSpeak();

            // Assert
            Assert.That(canSpeak, Is.False);
            Assert.That(_pause.IsPaused(_resetsAt.AddMinutes(-1)), Is.True);
            Assert.That(_pause.IsPaused(_resetsAt), Is.False);
        }

        [Test]
        public async Task CanSpeak_WhenTheCharactersAreGoneAndTheResetIsUnknown_ShouldRestTheVoiceForSixHours()
        {
            // Arrange
            Subscription(31_000, 30_000);

            // Act
            var canSpeak = await _service.CanSpeak();

            // Assert
            Assert.That(canSpeak, Is.False);
            Assert.That(_pause.IsPaused(_now.AddHours(5)), Is.True);
            Assert.That(_pause.IsPaused(_now.AddHours(6)), Is.False);
        }

        [Test]
        public async Task CanSpeak_WhenTheKeyCantReadTheSubscription_ShouldRestTheVoiceForTenMinutes()
        {
            // Arrange
            _elevenLabs.Setup(x => x.GetSubscription()).ReturnsAsync((ElevenLabsSubscription?)null);

            // Act
            var canSpeak = await _service.CanSpeak();

            // Assert
            Assert.That(canSpeak, Is.False);
            Assert.That(_pause.IsPaused(_now.AddMinutes(9)), Is.True);
            Assert.That(_pause.IsPaused(_now.AddMinutes(10)), Is.False);
        }

        [Test]
        public async Task CanSpeak_WhileResting_ShouldNotAskElevenLabs()
        {
            // Arrange
            _pause.PauseUntil(_now.AddHours(1), "test");

            // Act
            var canSpeak = await _service.CanSpeak();

            // Assert
            Assert.That(canSpeak, Is.False);
            _elevenLabs.Verify(x => x.GetSubscription(), Times.Never);
        }

        [Test]
        public async Task Speak_ShouldSpeakInTheChosenModel()
        {
            // Arrange
            var speech = new HostSpeech { Data = [1], ContentType = "audio/mpeg", DurationSeconds = 1 };
            _elevenLabs.Setup(x => x.Speak("Hello", "voice-1", "eleven_v3")).ReturnsAsync(speech);

            // Act
            var result = await _service.Speak("Hello", "voice-1");

            // Assert
            Assert.That(result, Is.SameAs(speech));
        }

        [Test]
        public async Task Speak_WhenTheVoiceIsMissing_ShouldReturnNull()
        {
            // Arrange
            _elevenLabs.Setup(x => x.Speak(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync((HostSpeech?)null);

            // Act
            var result = await _service.Speak("Hello", "missing");

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async System.Threading.Tasks.Task Speak_WhenElevenLabsIsOutOfCharacters_ShouldRestTheVoiceAndThrow()
        {
            // Arrange
            _elevenLabs.Setup(x => x.Speak(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new VoiceQuotaExceededException("out"));
            await

                        // Act & Assert
                        Assert.ThrowsAsync<VoiceQuotaExceededException>(() => _service.Speak("Hello", "voice-1"));
            Assert.That(_pause.IsPaused(_now.AddHours(5)), Is.True);
        }

        [Test]
        public async Task Speak_WhenElevenLabsRefusesThePlan_ShouldRestTheVoiceForAnHourAndThrow()
        {
            // Arrange
            _elevenLabs.Setup(x => x.Speak(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new VoiceRefusedException("paid_plan_required"));

            // Act & Assert
            await Assert.ThrowsAsync<VoiceRefusedException>(() => _service.Speak("Hello", "voice-1"));
            Assert.That(_pause.IsPaused(_now.AddMinutes(59)), Is.True);
            Assert.That(_pause.IsPaused(_now.AddHours(1)), Is.False);
        }

        [Test]
        public async System.Threading.Tasks.Task Speak_WhenElevenLabsIsDown_ShouldThrowWithoutRestingTheVoice()
        {
            // Arrange
            _elevenLabs.Setup(x => x.Speak(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new ExternalServiceException("down"));
            await

                        // Act & Assert
                        Assert.ThrowsAsync<ExternalServiceException>(() => _service.Speak("Hello", "voice-1"));
            Assert.That(_pause.IsPaused(_now), Is.False);
        }
    }
}
