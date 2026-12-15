using SkiaSharp;
using System.Globalization;

namespace Rabbithole.Domain.Extensions
{
    public static class SkiaTextExtensions
    {
        /// <summary>The text, cut short with an ellipsis when it's wider than maxWidth in this font. Cuts between whole characters, never inside an emoji or accent</summary>
        public static string Ellipsize(this SKFont font, string text, float maxWidth)
        {
            if (font.MeasureText(text) <= maxWidth)
            {
                return text;
            }

            var characters = new StringInfo(text);

            for (var length = characters.LengthInTextElements - 1; length > 0; length--)
            {
                var candidate = $"{characters.SubstringByTextElements(0, length).TrimEnd()}...";

                if (font.MeasureText(candidate) <= maxWidth)
                {
                    return candidate;
                }
            }

            return "...";
        }

        /// <summary>The font size that fits the text in maxWidth, never bigger than the font's own size</summary>
        public static float SizeToFit(this SKFont font, string text, float maxWidth)
        {
            var width = font.MeasureText(text);
            return width <= maxWidth || width == 0 ? font.Size : font.Size * maxWidth / width;
        }
    }
}
