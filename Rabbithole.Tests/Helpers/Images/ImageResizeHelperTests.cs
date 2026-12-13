using Rabbithole.Domain.Helpers.Images;
using SkiaSharp;

namespace Rabbithole.Tests.Helpers.Images
{
    [TestFixture]
    public class ImageResizeHelperTests
    {
        private static byte[] Png(int width, int height)
        {
            using var surface = SKSurface.Create(new SKImageInfo(width, height));
            surface.Canvas.Clear(SKColors.Teal);
            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }

        [TestCase(1200, 1200)]
        [TestCase(900, 400)]
        [TestCase(80, 120)]
        public void ResizeToSquareJpeg_ShouldMakeASquareJpegOfTheSize(int width, int height)
        {
            // Act
            var resized = new ImageResizeHelper().ResizeToSquareJpeg(Png(width, height), 160);

            // Assert
            Assert.That(resized, Is.Not.Null);
            using var decoded = SKBitmap.Decode(resized);
            Assert.That(decoded.Width, Is.EqualTo(160));
            Assert.That(decoded.Height, Is.EqualTo(160));
            using var codec = SKCodec.Create(new MemoryStream(resized!));
            Assert.That(codec.EncodedFormat, Is.EqualTo(SKEncodedImageFormat.Jpeg));
        }

        [Test]
        public void ResizeToSquareJpeg_WhenTheDataIsntAnImage_ShouldReturnNull()
        {
            // Act
            var resized = new ImageResizeHelper().ResizeToSquareJpeg("<html>not an image</html>"u8.ToArray(), 160);

            // Assert
            Assert.That(resized, Is.Null);
        }
    }
}
