using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Helpers.Images;
using SkiaSharp;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class SkiaTextExtensionsTests
    {
        private EmbeddedFontProvider _fontProvider = null!;
        private SKFont _font = null!;

        [SetUp]
        public void SetUp()
        {
            _fontProvider = new EmbeddedFontProvider();
            _font = new SKFont(_fontProvider.BodySemiBold, 40);
        }

        [TearDown]
        public void TearDown()
        {
            _font.Dispose();
            _fontProvider.Dispose();
        }

        [Test]
        public void Ellipsize_WhenTheTextFits_ShouldReturnItUnchanged()
        {
            // Act
            var result = _font.Ellipsize("Harbour Lights", 1000);

            // Assert
            Assert.That(result, Is.EqualTo("Harbour Lights"));
        }

        [Test]
        public void Ellipsize_WhenTheTextIsTooWide_ShouldCutItWithAnEllipsisThatFits()
        {
            // Act
            var result = _font.Ellipsize("A song title that goes on for far too long to fit", 300);

            // Assert
            Assert.That(result, Does.EndWith("..."));
            Assert.That(result, Does.StartWith("A song"));
            Assert.That(_font.MeasureText(result), Is.LessThanOrEqualTo(300));
        }

        [Test]
        public void Ellipsize_ShouldNotLeaveASpaceBeforeTheEllipsis()
        {
            // Act
            var result = _font.Ellipsize("Aaaa Bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", _font.MeasureText("Aaaa B...") - 1);

            // Assert
            Assert.That(result, Is.EqualTo("Aaaa..."));
        }

        [Test]
        public void Ellipsize_ShouldNeverSplitAnEmoji()
        {
            // Act
            var result = _font.Ellipsize("Ab👍🏽cdefghijklmnopqrstuvwxyz", _font.MeasureText("Ab👍🏽..."));

            // Assert
            Assert.That(result, Is.EqualTo("Ab👍🏽...").Or.EqualTo("Ab..."));
        }

        [Test]
        public void Ellipsize_WhenNothingFits_ShouldReturnJustTheEllipsis()
        {
            // Act
            var result = _font.Ellipsize("Harbour Lights", 1);

            // Assert
            Assert.That(result, Is.EqualTo("..."));
        }

        [Test]
        public void SizeToFit_WhenTheTextFits_ShouldKeepTheFontSize()
        {
            // Act
            var size = _font.SizeToFit("1,234", 1000);

            // Assert
            Assert.That(size, Is.EqualTo(40));
        }

        [Test]
        public void SizeToFit_WhenTheTextIsTooWide_ShouldShrinkItToTheWidth()
        {
            // Arrange
            var width = _font.MeasureText("123,456,789");

            // Act
            var size = _font.SizeToFit("123,456,789", width / 2);

            // Assert
            Assert.That(size, Is.EqualTo(20).Within(0.01));
        }
    }
}
