using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Stations;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Stations
{
    [TestFixture]
    public class StationHostSettingsHelperTests
    {
        private static StationHostSettingsHelper Create(Dictionary<EnvironmentalSettingEnum, string>? settings = null) =>
            new(MockFactory.CreateEnvironmentalSettingHelper(settings).Object);

        [Test]
        public void Defaults_WhenNothingIsSet_ShouldLeaveTheHostOffWithItsDefaults()
        {
            // Arrange
            var helper = Create();

            // Assert
            Assert.That(helper.IsHostOn(), Is.False);
            Assert.That(helper.GetHostName(), Is.EqualTo("Dougie Burrows"));
            Assert.That(helper.GetVoiceModelId(), Is.EqualTo("eleven_flash_v2_5"));
            Assert.That(helper.VoiceTakesAudioTags(), Is.False);
            Assert.That(helper.GetWriter(), Is.EqualTo(HostLineWriterKind.Claude));
            Assert.That(helper.GetOptionalSetting(EnvironmentalSettingEnum.AnthropicApiKey), Is.Empty);
        }

        [TestCase("eleven_v3", true)]
        [TestCase("eleven_v4", true)]
        [TestCase("eleven_v4_turbo", true)]
        [TestCase("eleven_flash_v2_5", false)]
        [TestCase("eleven_multilingual_v2", false)]
        public void VoiceTakesAudioTags_ShouldBeTrueOnlyForTheV3AndV4Models(string model, bool expected)
        {
            // Arrange
            var helper = Create(new() { [EnvironmentalSettingEnum.ElevenLabsModelId] = model });

            // Act & Assert
            Assert.That(helper.VoiceTakesAudioTags(), Is.EqualTo(expected));
        }

        [Test]
        public void Settings_WhenSet_ShouldBeUsed()
        {
            // Arrange
            var helper = Create(new()
            {
                [EnvironmentalSettingEnum.ElevenLabsVoiceId] = " voice-1 ",
                [EnvironmentalSettingEnum.StationHostName] = "Bunny Bennett",
                [EnvironmentalSettingEnum.ElevenLabsModelId] = "eleven_v3",
                [EnvironmentalSettingEnum.StationHostWriter] = "gemini"
            });

            // Assert
            Assert.That(helper.IsHostOn(), Is.True);
            Assert.That(helper.GetVoiceId(), Is.EqualTo("voice-1"));
            Assert.That(helper.GetHostName(), Is.EqualTo("Bunny Bennett"));
            Assert.That(helper.VoiceTakesAudioTags(), Is.True);
            Assert.That(helper.GetWriter(), Is.EqualTo(HostLineWriterKind.Gemini));
        }

        [Test]
        public void GetWriter_WhenTheSettingIsUnknown_ShouldUseClaude()
        {
            // Arrange
            var helper = Create(new() { [EnvironmentalSettingEnum.StationHostWriter] = "Shakespeare" });

            // Assert
            Assert.That(helper.GetWriter(), Is.EqualTo(HostLineWriterKind.Claude));
        }
    }
}
