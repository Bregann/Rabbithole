using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class LoudnessExtensionsTests
    {
        [TestCase(-9.5, 0.99, -8.5)]
        [TestCase(6.0, 0.4, -24)]
        [TestCase(0, 0.83, -18)]
        public void TaggedLoudness_WithATag_ShouldBeWhatTheGainStandsFor(double gain, double peak, double expected)
        {
            // Arrange
            var song = new NavidromeSong { ReplayGain = new NavidromeReplayGain { TrackGain = gain, TrackPeak = peak } };

            // Act & Assert
            Assert.That(song.TaggedLoudness(), Is.EqualTo(expected));
        }

        [TestCase(null, null)]
        [TestCase(0, null)]
        [TestCase(0, 0)]
        [TestCase(0, 1)]
        public void TaggedLoudness_WithoutATag_ShouldBeNull(double? gain, double? peak)
        {
            // Arrange
            var song = new NavidromeSong { ReplayGain = new NavidromeReplayGain { TrackGain = gain, TrackPeak = peak } };

            // Act & Assert
            Assert.That(song.TaggedLoudness(), Is.Null);
            Assert.That(new NavidromeSong().TaggedLoudness(), Is.Null);
        }

        [Test]
        public void ParseIntegratedLoudness_ShouldReadTheSummary()
        {
            // Arrange
            const string output = """
                [Parsed_ebur128_0 @ 0x5581] Summary:

                  Integrated loudness:
                    I:          -9.3 LUFS
                    Threshold: -19.6 LUFS

                  Loudness range:
                    LRA:         5.1 LU
                    Threshold: -29.5 LUFS
                """;

            // Act & Assert
            Assert.That(output.ParseIntegratedLoudness(), Is.EqualTo(-9.3));
        }

        [TestCase("    I:         -70.0 LUFS")]
        [TestCase("    I:          -inf LUFS")]
        [TestCase("Invalid data found when processing input")]
        [TestCase("")]
        public void ParseIntegratedLoudness_OfSilenceOrNothing_ShouldBeNull(string output)
        {
            Assert.That(output.ParseIntegratedLoudness(), Is.Null);
        }
    }
}
