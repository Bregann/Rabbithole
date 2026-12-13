using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class FileNameExtensionsTests
    {
        [TestCase("The Lantern Keeper", "The Lantern Keeper")]
        [TestCase("  Ada   Wren ", "Ada Wren")]
        [TestCase("AC/DC: Live?", "AC DC Live")]
        [TestCase("..\\..\\etc", "etc")]
        [TestCase("../secret", "secret")]
        [TestCase(".hidden", "hidden")]
        [TestCase("@eaDir", "eaDir")]
        [TestCase("Trailing dots...", "Trailing dots")]
        [TestCase("..", null)]
        [TestCase("   ", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void ToSafeFileName_ShouldLeaveOneSafeName(string? value, string? expected)
        {
            // Act & Assert
            Assert.That(value.ToSafeFileName(), Is.EqualTo(expected));
        }

        [Test]
        public void ToSafeFileName_WhenTooLong_ShouldShortenIt()
        {
            // Act & Assert
            Assert.That(new string('a', 200).ToSafeFileName(50), Has.Length.EqualTo(50));
        }

        [TestCase("01 - Arrival.MP3", "01 - Arrival.mp3")]
        [TestCase("cover?.jpg", "cover.jpg")]
        [TestCase("no extension", null)]
        [TestCase(".mp3", null)]
        public void ToSafeFileNameWithExtension_ShouldKeepTheExtension(string value, string? expected)
        {
            // Act & Assert
            Assert.That(value.ToSafeFileNameWithExtension(), Is.EqualTo(expected));
        }

        [Test]
        public void ToSafeFileNameWithExtension_WhenTooLong_ShouldShortenTheNameAndKeepTheExtension()
        {
            // Act
            var name = $"{new string('a', 200)}.m4b".ToSafeFileNameWithExtension(60);

            // Assert
            Assert.That(name, Has.Length.EqualTo(60));
            Assert.That(name, Does.EndWith(".m4b"));
        }
    }
}
