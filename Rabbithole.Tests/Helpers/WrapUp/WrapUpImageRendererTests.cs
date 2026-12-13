using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.Helpers.WrapUp;
using SkiaSharp;

namespace Rabbithole.Tests.Helpers.WrapUp
{
    [TestFixture]
    public class WrapUpImageRendererTests
    {
        private EmbeddedFontProvider _fontProvider = null!;
        private WrapUpImageRenderer _renderer = null!;

        [SetUp]
        public void SetUp()
        {
            _fontProvider = new EmbeddedFontProvider();
            _renderer = new WrapUpImageRenderer(_fontProvider, new RabbitholeLogoPainter());
        }

        [TearDown]
        public void TearDown()
        {
            _fontProvider.Dispose();
        }

        private static byte[] Cover(SKColor colour)
        {
            using var surface = SKSurface.Create(new SKImageInfo(160, 160));
            surface.Canvas.Clear(colour);
            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }

        private static WrapUpImageContent Content(int count, byte[]? image = null)
        {
            return new WrapUpImageContent
            {
                Year = 2026,
                IsFinished = true,
                Minutes = 48213,
                ListenCount = 13021,
                TopSongs = [.. Enumerable.Range(1, count).Select(i => new WrapUpImageEntry { Title = $"Song {i}", Subtitle = $"Artist {i}", Image = image })],
                TopArtists = [.. Enumerable.Range(1, count).Select(i => new WrapUpImageEntry { Title = $"Artist {i}", Image = image })]
            };
        }

        [Test]
        public void Render_ShouldMakeAStorySizedPng()
        {
            // Act
            var png = _renderer.Render(Content(5));

            // Assert
            using var codec = SKCodec.Create(new MemoryStream(png));
            Assert.That(codec.EncodedFormat, Is.EqualTo(SKEncodedImageFormat.Png));
            Assert.That(codec.Info.Width, Is.EqualTo(1080));
            Assert.That(codec.Info.Height, Is.EqualTo(1920));
        }

        [Test]
        public void Render_ShouldDrawTheArtworkInTheRows()
        {
            // Act
            var png = _renderer.Render(Content(5, Cover(SKColors.Teal)));

            // Assert: the middle of the first song's cover
            using var bitmap = SKBitmap.Decode(png);
            Assert.That(bitmap.GetPixel(188, 1391), Is.EqualTo(SKColors.Teal));
        }

        [Test]
        public void Render_ShouldDrawTheLogo()
        {
            // Act
            var png = _renderer.Render(Content(5));

            // Assert: the top of the logo's rim
            using var bitmap = SKBitmap.Decode(png);
            Assert.That(bitmap.GetPixel(130, 92), Is.EqualTo(SKColor.Parse("#E8423F")));
        }

        [Test]
        public void Render_WhenTheArtworkIsntAnImage_ShouldDrawAPlaceholderInstead()
        {
            // Act
            var png = _renderer.Render(Content(5, "<html>not an image</html>"u8.ToArray()));

            // Assert: the placeholder tile's corner, away from its letter
            using var bitmap = SKBitmap.Decode(png);
            Assert.That(bitmap.GetPixel(162, 1368), Is.EqualTo(SKColor.Parse("#221D1B")));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(9)]
        public void Render_WithAnyNumberOfEntries_ShouldStillMakeTheImage(int count)
        {
            // Act
            var png = _renderer.Render(Content(count));

            // Assert
            using var bitmap = SKBitmap.Decode(png);
            Assert.That(bitmap.Width, Is.EqualTo(1080));
        }

        [Test]
        public void Render_WithLongNamesAndHugeNumbers_ShouldStillMakeTheImage()
        {
            // Arrange
            var content = Content(5);
            content.Minutes = int.MaxValue;
            content.ListenCount = int.MaxValue;
            content.TopSongs[0].Title = string.Concat(Enumerable.Repeat("A very long title ", 20));
            content.TopArtists[0].Title = "";

            // Act
            var png = _renderer.Render(content);

            // Assert
            using var bitmap = SKBitmap.Decode(png);
            Assert.That(bitmap.Height, Is.EqualTo(1920));
        }
    }
}
