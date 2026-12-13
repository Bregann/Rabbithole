using Rabbithole.Domain.Helpers.Images;
using SkiaSharp;

namespace Rabbithole.Tests.Helpers.Images
{
    [TestFixture]
    public class RabbitholeLogoPainterTests
    {
        [Test]
        public void Draw_ShouldDrawTheRoundMarkInsideTheSquare()
        {
            // Arrange
            using var bitmap = new SKBitmap(new SKImageInfo(128, 128, SKColorType.Rgba8888, SKAlphaType.Premul));
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);

            // Act
            new RabbitholeLogoPainter().Draw(canvas, 0, 0, 128);

            // Assert
            Assert.That(bitmap.GetPixel(1, 1).Alpha, Is.EqualTo(0), "the corners are outside the circle");
            Assert.That(bitmap.GetPixel(64, 10), Is.EqualTo(SKColor.Parse("#E8423F")), "the rim");
            Assert.That(bitmap.GetPixel(64, 95), Is.EqualTo(SKColor.Parse("#F3EEE9")), "the rabbit's face");
        }

        [Test]
        public void Draw_ShouldDrawAtThePositionAndSizeGiven()
        {
            // Arrange
            using var bitmap = new SKBitmap(new SKImageInfo(200, 100, SKColorType.Rgba8888, SKAlphaType.Premul));
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);

            // Act
            new RabbitholeLogoPainter().Draw(canvas, 100, 20, 64);

            // Assert
            Assert.That(bitmap.GetPixel(50, 52).Alpha, Is.EqualTo(0), "nothing left of the logo");
            Assert.That(bitmap.GetPixel(132, 26), Is.EqualTo(SKColor.Parse("#E8423F")), "the rim at the top of the logo");
        }
    }
}
