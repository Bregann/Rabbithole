using Rabbithole.Domain.Interfaces.Helpers.Images;
using SkiaSharp;

namespace Rabbithole.Domain.Helpers.Images
{
    public class RabbitholeLogoPainter : IRabbitholeLogoPainter
    {
        // The app's brandColours (rabbithole.app/constants/theme.ts); keep the two in step
        private static readonly SKColor _rim = SKColor.Parse("#E8423F");
        private static readonly SKColor _wall = SKColor.Parse("#B02D2B");
        private static readonly SKColor _depth = SKColor.Parse("#5E1614");
        private static readonly SKColor _hole = SKColor.Parse("#100E0D");
        private static readonly SKColor _rabbit = SKColor.Parse("#F3EEE9");

        /// <summary>The app's logo is drawn on a 32 by 32 view box</summary>
        private const float ViewBox = 32;

        public void Draw(SKCanvas canvas, float x, float y, float size)
        {
            using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };

            canvas.Save();
            canvas.Translate(x, y);
            canvas.Scale(size / ViewBox);

            Circle(canvas, paint, _rim, 16, 16, 15);
            Circle(canvas, paint, _wall, 16, 17.8f, 11.6f);
            Circle(canvas, paint, _depth, 16, 19.4f, 8.4f);
            Circle(canvas, paint, _hole, 16, 20.6f, 5.6f);

            Ear(canvas, paint, -10, 14.4f, 13.1f);
            Ear(canvas, paint, 10, 17.6f, 16.3f);

            Circle(canvas, paint, _rabbit, 16, 21.5f, 3.6f);
            Circle(canvas, paint, _hole, 14.7f, 21, 0.5f);
            Circle(canvas, paint, _hole, 17.3f, 21, 0.5f);
            paint.Color = _rim;
            canvas.DrawOval(16, 22.3f, 0.55f, 0.4f, paint);

            canvas.Restore();
        }

        private static void Circle(SKCanvas canvas, SKPaint paint, SKColor colour, float cx, float cy, float radius)
        {
            paint.Color = colour;
            canvas.DrawCircle(cx, cy, radius, paint);
        }

        /// <summary>An ear leaning out from the hole: the outer ear, then the inner ear in the rim colour</summary>
        private static void Ear(SKCanvas canvas, SKPaint paint, float degrees, float pivotX, float left)
        {
            canvas.Save();
            canvas.RotateDegrees(degrees, pivotX, 19.5f);
            paint.Color = _rabbit;
            canvas.DrawRoundRect(SKRect.Create(left, 10.6f, 2.6f, 9.6f), 1.3f, 1.3f, paint);
            paint.Color = _rim;
            canvas.DrawRoundRect(SKRect.Create(left + 0.8f, 12.4f, 1, 5.4f), 0.5f, 0.5f, paint);
            canvas.Restore();
        }
    }
}
