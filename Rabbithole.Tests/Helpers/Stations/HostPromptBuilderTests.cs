using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Stations;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Stations
{
    [TestFixture]
    public class HostPromptBuilderTests
    {
        private static HostPromptBuilder Create(string model = "eleven_flash_v2_5") => new(new StationHostSettingsHelper(MockFactory.CreateEnvironmentalSettingHelper(new()
        {
            [EnvironmentalSettingEnum.StationHostName] = "Dougie",
            [EnvironmentalSettingEnum.ElevenLabsModelId] = model
        }).Object));

        [Test]
        public void Build_ForAnArtistIntro_ShouldNameTheHostAndTheArtist()
        {
            // Act
            var prompt = Create().Build(StationSegment.UpNext, "AC/DC", []);

            // Assert
            Assert.That(prompt.SystemPrompt, Does.Contain("You are Dougie"));
            Assert.That(prompt.SystemPrompt, Does.Contain("Don't write stage directions"));
            Assert.That(prompt.UserPrompt, Does.Contain("by AC/DC"));
            Assert.That(prompt.UserPrompt, Does.Not.Contain("already said"));
        }

        [Test]
        public void Build_WithEarlierLines_ShouldAskForSomethingDifferent()
        {
            // Act
            var prompt = Create().Build(StationSegment.Ident, "Rock Radio", ["Rock Radio, rocking your socks"]);

            // Assert
            Assert.That(prompt.UserPrompt, Does.Contain("\"Rock Radio\""));
            Assert.That(prompt.UserPrompt, Does.Contain("say something different"));
            Assert.That(prompt.UserPrompt, Does.Contain("- Rock Radio, rocking your socks"));
        }

        [Test]
        public void Build_WithAVoiceThatTakesAudioTags_ShouldAllowOne()
        {
            // Act
            var prompt = Create("eleven_v3").Build(StationSegment.Bit, "weather", []);

            // Assert
            Assert.That(prompt.SystemPrompt, Does.Contain("[laughs]"));
            Assert.That(prompt.UserPrompt, Does.Contain("weather forecast"));
        }

        [TestCase("weather", "weather forecast")]
        [TestCase("advert", "advert")]
        [TestCase("dedication", "dedication")]
        [TestCase("traffic", "traffic")]
        [TestCase("competition", "competition")]
        [TestCase("horoscope", "horoscope")]
        [TestCase("rabbitthought", "rabbits")]
        [TestCase("nonsense", "rabbits")]
        public void Build_ForABit_ShouldDescribeItsTheme(string theme, string expected)
        {
            // Act
            var prompt = Create().Build(StationSegment.Bit, theme, []);

            // Assert
            Assert.That(prompt.UserPrompt, Does.Contain(expected));
        }

        [TestCase("  \"Hello there!\"  ", "Hello there!")]
        [TestCase("Dougie: Hello\n\nthere!", "Hello there!")]
        [TestCase("Line: Hi.", "Hi.")]
        [TestCase("   ", null)]
        [TestCase(null, null)]
        public void CleanLine_ShouldTidyWhatTheWriterSent(string? line, string? expected)
        {
            // Act
            var result = Create().CleanLine(line);

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public void CleanLine_WhenTooLong_ShouldCutAtTheLastSentenceThatFits()
        {
            // Arrange
            var line = "Short one. " + new string('a', 500);

            // Act
            var result = Create().CleanLine(line);

            // Assert
            Assert.That(result, Is.EqualTo("Short one."));
        }
    }
}
