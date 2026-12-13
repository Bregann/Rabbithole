using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Images;
using Rabbithole.Domain.Interfaces.Helpers.WrapUp;
using SkiaSharp;
using System.Globalization;

namespace Rabbithole.Domain.Helpers.WrapUp
{
    /// <summary>
    /// The share image, in the app's Dark theme with its red accent: the logo and name, the year, the two big numbers,
    /// then the top five artists and songs. Story-sized so it fits a phone screen and an Instagram or WhatsApp story
    /// </summary>
    public class WrapUpImageRenderer(IFontProvider fonts, IRabbitholeLogoPainter logoPainter) : IWrapUpImageRenderer
    {
        public const int Width = 1080;
        public const int Height = 1920;
        public const int ShownCount = 5;

        private const float Margin = 88;
        private const float RowHeight = 92;
        private const float ArtSize = 72;

        // The app's Dark theme (rabbithole.app/constants/theme.ts)
        private static readonly SKColor _background = SKColor.Parse("#100E0D");
        private static readonly SKColor _raised = SKColor.Parse("#221D1B");
        private static readonly SKColor _border = SKColor.Parse("#2B2624");
        private static readonly SKColor _text = SKColor.Parse("#F3EEE9");
        private static readonly SKColor _muted = SKColor.Parse("#A39B95");
        private static readonly SKColor _subtle = SKColor.Parse("#8A817C");
        private static readonly SKColor _faint = SKColor.Parse("#6A615C");
        private static readonly SKColor _red = SKColor.Parse("#E8423F");
        private static readonly SKColor _wall = SKColor.Parse("#B02D2B");
        private static readonly SKColor _depth = SKColor.Parse("#5E1614");

        public byte[] Render(WrapUpImageContent content)
        {
            using var surface = SKSurface.Create(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul));
            var canvas = surface.Canvas;

            DrawBackground(canvas);
            DrawHeader(canvas);
            DrawYear(canvas, content);
            DrawNumbers(canvas, content);

            DrawSectionLabel(canvas, "TOP ARTISTS", 770);
            DrawRows(canvas, content.TopArtists, 795, round: true);

            DrawSectionLabel(canvas, "TOP SONGS", 1320);
            DrawRows(canvas, content.TopSongs, 1345, round: false);

            using var snapshot = surface.Snapshot();
            using var encoded = snapshot.Encode(SKEncodedImageFormat.Png, 100);
            return encoded.ToArray();
        }

        /// <summary>A red glow coming up out of a hole in the top right, ringed like the logo, over the dark background</summary>
        private static void DrawBackground(SKCanvas canvas)
        {
            canvas.Clear(_background);

            var centre = new SKPoint(Width * 0.86f, 250);

            using (var glow = new SKPaint { IsAntialias = true })
            {
                glow.Shader = SKShader.CreateRadialGradient(centre, 820,
                    [_red.WithAlpha(0x70), _wall.WithAlpha(0x38), _depth.WithAlpha(0x14), SKColors.Transparent],
                    [0, 0.3f, 0.65f, 1], SKShaderTileMode.Clamp);
                canvas.DrawRect(0, 0, Width, Height, glow);
            }

            using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 })
            {
                float[] radii = [150, 250, 370, 510, 670, 850];

                for (var i = 0; i < radii.Length; i++)
                {
                    ring.Color = _red.WithAlpha((byte)(0x48 - (i * 0x0A)));
                    canvas.DrawCircle(centre, radii[i], ring);
                }
            }

            using var hole = new SKPaint { IsAntialias = true };
            hole.Shader = SKShader.CreateRadialGradient(centre, 150, [_background, _background.WithAlpha(0xC0), SKColors.Transparent], [0, 0.55f, 1], SKShaderTileMode.Clamp);
            canvas.DrawCircle(centre, 150, hole);
        }

        /// <summary>The logo and the Rabbithole name, like the app's header</summary>
        private void DrawHeader(SKCanvas canvas)
        {
            const float logoSize = 84;
            const float top = 84;
            logoPainter.Draw(canvas, Margin, top, logoSize);

            using var font = Font(fonts.Heading, 54);
            using var paint = Paint(_text);
            canvas.DrawText("Rabbithole", Margin + logoSize + 24, top + (logoSize / 2) - (font.Metrics.Ascent / 2) - (font.Metrics.Descent / 2), SKTextAlign.Left, font, paint);
        }

        private void DrawYear(SKCanvas canvas, WrapUpImageContent content)
        {
            using var label = Font(fonts.Mono, 30);
            using var red = Paint(_red);
            canvas.DrawText(content.IsFinished ? "YOUR YEAR IN MUSIC" : "YOUR YEAR SO FAR", Margin, 290, SKTextAlign.Left, label, red);

            using var year = Font(fonts.Heading, 220);
            using var text = Paint(_text);
            canvas.DrawText(content.Year.ToString(CultureInfo.InvariantCulture), Margin - 8, 470, SKTextAlign.Left, year, text);
        }

        private void DrawNumbers(SKCanvas canvas, WrapUpImageContent content)
        {
            var columnWidth = (Width - (Margin * 2) - 40) / 2;
            DrawNumber(canvas, content.Minutes, "MINUTES LISTENED", Margin, columnWidth, _red);
            DrawNumber(canvas, content.ListenCount, "SONGS PLAYED", Margin + columnWidth + 40, columnWidth, _text);

            using var divider = new SKPaint { Color = _border, StrokeWidth = 2 };
            canvas.DrawLine(Margin, 700, Width - Margin, 700, divider);
        }

        private void DrawNumber(SKCanvas canvas, int value, string label, float x, float width, SKColor colour)
        {
            var number = value.ToString("N0", CultureInfo.InvariantCulture);

            using var font = Font(fonts.Heading, 104);
            font.Size = font.SizeToFit(number, width);
            using var paint = Paint(colour);
            canvas.DrawText(number, x, 600, SKTextAlign.Left, font, paint);

            using var labelFont = Font(fonts.Mono, 26);
            using var labelPaint = Paint(_subtle);
            canvas.DrawText(label, x, 646, SKTextAlign.Left, labelFont, labelPaint);
        }

        private void DrawSectionLabel(SKCanvas canvas, string label, float baseline)
        {
            using var font = Font(fonts.Mono, 28);
            using var paint = Paint(_red);
            canvas.DrawText(label, Margin, baseline, SKTextAlign.Left, font, paint);
        }

        /// <summary>Up to five numbered rows from the given top; artists get round pictures, songs rounded squares</summary>
        private void DrawRows(SKCanvas canvas, WrapUpImageEntry[] entries, float top, bool round)
        {
            using var rankFont = Font(fonts.Heading, 40);
            using var rankPaint = Paint(_faint);
            using var titleFont = Font(fonts.BodySemiBold, entries.Any(x => x.Subtitle != null) ? 36 : 40);
            using var titlePaint = Paint(_text);
            using var subtitleFont = Font(fonts.BodyMedium, 28);
            using var subtitlePaint = Paint(_muted);

            const float artLeft = Margin + 64;
            const float textLeft = artLeft + ArtSize + 28;
            const float textWidth = Width - Margin - textLeft;

            foreach (var (entry, index) in entries.Take(ShownCount).Select((x, i) => (x, i)))
            {
                var rowTop = top + (index * RowHeight);
                var middle = rowTop + (RowHeight / 2);

                canvas.DrawText((index + 1).ToString(CultureInfo.InvariantCulture), Margin, middle + 14, SKTextAlign.Left, rankFont, rankPaint);
                DrawArt(canvas, entry, SKRect.Create(artLeft, middle - (ArtSize / 2), ArtSize, ArtSize), round);

                if (entry.Subtitle == null)
                {
                    canvas.DrawText(titleFont.Ellipsize(entry.Title, textWidth), textLeft, middle + 14, SKTextAlign.Left, titleFont, titlePaint);
                    continue;
                }

                canvas.DrawText(titleFont.Ellipsize(entry.Title, textWidth), textLeft, middle - 4, SKTextAlign.Left, titleFont, titlePaint);
                canvas.DrawText(subtitleFont.Ellipsize(entry.Subtitle, textWidth), textLeft, middle + 32, SKTextAlign.Left, subtitleFont, subtitlePaint);
            }
        }

        /// <summary>The artwork cropped to fill the square, or the first letter on a plain tile when there's none</summary>
        private void DrawArt(SKCanvas canvas, WrapUpImageEntry entry, SKRect rect, bool round)
        {
            var radius = round ? rect.Width / 2 : 10;
            using var image = entry.Image == null ? null : SKImage.FromEncodedData(entry.Image);

            canvas.Save();
            canvas.ClipRoundRect(new SKRoundRect(rect, radius), SKClipOperation.Intersect, true);

            if (image != null && image.Width > 0 && image.Height > 0)
            {
                var side = Math.Min(image.Width, image.Height);
                var source = SKRect.Create((image.Width - side) / 2f, (image.Height - side) / 2f, side, side);
                canvas.DrawImage(image, source, rect, new SKSamplingOptions(SKCubicResampler.Mitchell));
            }
            else
            {
                canvas.Clear(_raised);

                using var font = Font(fonts.Heading, 34);
                using var paint = Paint(_muted);
                var initial = new StringInfo(entry.Title.Trim()).LengthInTextElements == 0 ? "?" : StringInfo.GetNextTextElement(entry.Title.Trim()).ToUpperInvariant();
                canvas.DrawText(initial, rect.MidX, rect.MidY - ((font.Metrics.Ascent + font.Metrics.Descent) / 2), SKTextAlign.Center, font, paint);
            }

            canvas.Restore();
        }

        private static SKFont Font(SKTypeface typeface, float size)
        {
            return new SKFont(typeface, size) { Edging = SKFontEdging.Antialias, Subpixel = true };
        }

        private static SKPaint Paint(SKColor colour)
        {
            return new SKPaint { Color = colour, IsAntialias = true };
        }
    }
}
