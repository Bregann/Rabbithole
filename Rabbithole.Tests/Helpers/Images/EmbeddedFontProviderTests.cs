using Rabbithole.Domain.Helpers.Images;
using SkiaSharp;

namespace Rabbithole.Tests.Helpers.Images
{
    [TestFixture]
    public class EmbeddedFontProviderTests
    {
        private EmbeddedFontProvider _fontProvider = null!;

        [SetUp]
        public void SetUp()
        {
            _fontProvider = new EmbeddedFontProvider();
        }

        [TearDown]
        public void TearDown()
        {
            _fontProvider.Dispose();
        }

        [Test]
        public void Typefaces_ShouldBeTheAppsEmbeddedFonts()
        {
            // Assert
            Assert.That(_fontProvider.Heading.FamilyName, Does.StartWith("Bricolage Grotesque"));
            Assert.That(_fontProvider.BodySemiBold.FamilyName, Does.StartWith("Inter"));
            Assert.That(_fontProvider.BodyMedium.FamilyName, Does.StartWith("Inter"));
            Assert.That(_fontProvider.Mono.FamilyName, Does.StartWith("JetBrains Mono"));
        }

        [Test]
        public void Typefaces_ShouldHaveGlyphsForText()
        {
            // Arrange
            using var heading = new SKFont(_fontProvider.Heading);
            using var body = new SKFont(_fontProvider.BodySemiBold);
            using var mono = new SKFont(_fontProvider.Mono);

            // Assert
            Assert.That(heading.ContainsGlyphs("Rabbithole 2026"), Is.True);
            Assert.That(body.ContainsGlyphs("Café Tacvba – Eres"), Is.True);
            Assert.That(mono.ContainsGlyphs("MINUTES LISTENED"), Is.True);
        }
    }
}
