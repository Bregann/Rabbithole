using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.MockStationHost;

namespace Rabbithole.Tests.MockStationHost
{
    [TestFixture]
    public class MockStationHostTests
    {
        [Test]
        public async Task MockHostLineWriter_ShouldAnswerWithACannedLine()
        {
            // Act
            var line = await new MockHostLineWriter().WriteLine(new HostLinePrompt { SystemPrompt = "", UserPrompt = "Introduce the next song" });

            // Assert
            Assert.That(line, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public async Task MockHostLineWriter_ForAnIdent_ShouldNameTheStation()
        {
            // Act
            var line = await new MockHostLineWriter().WriteLine(new HostLinePrompt { SystemPrompt = "", UserPrompt = "Say which station this is: \"Rock Radio\"." });

            // Assert
            Assert.That(line, Does.StartWith("You're tuned to Rock Radio."));
        }

        [Test]
        public async Task MockHostLineWriter_WhenAskedToDecline_ShouldReturnNull()
        {
            // Act
            var line = await new MockHostLineWriter().WriteLine(new HostLinePrompt { SystemPrompt = "", UserPrompt = "please decline" });

            // Assert
            Assert.That(line, Is.Null);
        }

        [Test]
        public async Task MockElevenLabsClient_ShouldSpeakAWavAboutAsLongAsTheLine()
        {
            // Act
            var speech = await new MockElevenLabsClient().Speak(new string('a', 90), "voice-1", "eleven_v3");

            // Assert
            Assert.That(speech, Is.Not.Null);
            Assert.That(speech!.ContentType, Is.EqualTo("audio/wav"));
            Assert.That(speech.DurationSeconds, Is.EqualTo(6));
            Assert.That(speech.Data[..4], Is.EqualTo("RIFF"u8.ToArray()));
        }

        [Test]
        public async Task MockElevenLabsClient_ForTheMissingVoice_ShouldReturnNull()
        {
            // Act
            var speech = await new MockElevenLabsClient().Speak("Hello", "missing", "eleven_v3");

            // Assert
            Assert.That(speech, Is.Null);
        }

        [Test]
        public async Task MockElevenLabsClient_ShouldHavePlentyOfCharactersLeft()
        {
            // Act
            var subscription = await new MockElevenLabsClient().GetSubscription();

            // Assert
            Assert.That(subscription, Is.Not.Null);
            Assert.That(subscription!.CharacterLimit - subscription.CharacterCount, Is.GreaterThan(10_000));
        }
    }
}
