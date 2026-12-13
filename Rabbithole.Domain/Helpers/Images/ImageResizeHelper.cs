using Rabbithole.Domain.Interfaces.Helpers.Images;
using SkiaSharp;

namespace Rabbithole.Domain.Helpers.Images
{
    public class ImageResizeHelper : IImageResizeHelper
    {
        private const int JpegQuality = 85;

        public byte[]? ResizeToSquareJpeg(byte[] data, int size)
        {
            // SKBitmap.Decode throws on data it has no codec for, so find the codec first
            using var codec = SKCodec.Create(new MemoryStream(data));

            if (codec == null)
            {
                return null;
            }

            using var source = SKBitmap.Decode(codec);

            if (source == null || source.Width == 0 || source.Height == 0)
            {
                return null;
            }

            // Artwork should be square already; crop the middle of any that isn't rather than squash it
            var side = Math.Min(source.Width, source.Height);
            var crop = SKRectI.Create((source.Width - side) / 2, (source.Height - side) / 2, side, side);

            using var surface = SKSurface.Create(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Premul));
            using var image = SKImage.FromBitmap(source);
            surface.Canvas.Clear(SKColors.Black);
            surface.Canvas.DrawImage(image, new SKRect(crop.Left, crop.Top, crop.Right, crop.Bottom), new SKRect(0, 0, size, size), new SKSamplingOptions(SKCubicResampler.Mitchell));

            using var snapshot = surface.Snapshot();
            using var encoded = snapshot.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
            return encoded.ToArray();
        }
    }
}
