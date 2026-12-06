using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class StreamQualityExtensionsTests
    {
        [TestCase(StreamQuality.High, 320, "mp3")]
        [TestCase(StreamQuality.Medium, 192, "mp3")]
        [TestCase(StreamQuality.Low, 128, "mp3")]
        [TestCase(StreamQuality.Original, 0, null)]
        public void ToNavidromeParameters_ShouldMatchTheQuality(StreamQuality quality, int expectedBitRate, string? expectedFormat)
        {
            // Act
            var bitRate = quality.ToMaxBitRate();
            var format = quality.ToTranscodeFormat();

            // Assert
            Assert.That(bitRate, Is.EqualTo(expectedBitRate));
            Assert.That(format, Is.EqualTo(expectedFormat));
        }
    }
}
