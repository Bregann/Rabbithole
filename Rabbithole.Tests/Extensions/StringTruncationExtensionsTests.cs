using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class StringTruncationExtensionsTests
    {
        [TestCase("Short", 10, "Short")]
        [TestCase("Exactly ten", 11, "Exactly ten")]
        [TestCase("Longer than the limit", 6, "Longer")]
        [TestCase("", 5, "")]
        [TestCase(null, 5, null)]
        public void Truncate_ShouldCutToAtMostMaxLength(string? value, int maxLength, string? expected)
        {
            // Act & Assert
            Assert.That(value.Truncate(maxLength), Is.EqualTo(expected));
        }

        [TestCase("Short text", 20)]
        [TestCase("Exactly ten", 11)]
        [TestCase("", 5)]
        [TestCase(null, 5)]
        public void TruncateAtWord_WhenTextFits_ShouldReturnItUnchanged(string? text, int maxLength)
        {
            // Act & Assert
            Assert.That(text.TruncateAtWord(maxLength), Is.EqualTo(text));
        }

        [Test]
        public void TruncateAtWord_WhenTextIsLonger_ShouldCutAtTheLastWordWithAnEllipsis()
        {
            // Act
            var result = "The quick brown fox jumps over the lazy dog".TruncateAtWord(20);

            // Assert
            Assert.That(result, Is.EqualTo("The quick brown fox..."));
        }

        [Test]
        public void TruncateAtWord_WhenCutFollowsPunctuation_ShouldDropThePunctuation()
        {
            // Act
            var result = "First part, then the second part".TruncateAtWord(15);

            // Assert
            Assert.That(result, Is.EqualTo("First part..."));
        }

        [Test]
        public void TruncateAtWord_WhenNoSpaceInTheSecondHalf_ShouldCutThroughTheWord()
        {
            // Act
            var result = "See https://example.com/a-very-long-link".TruncateAtWord(20);

            // Assert
            Assert.That(result, Is.EqualTo("See https://example..."));
        }
    }
}
