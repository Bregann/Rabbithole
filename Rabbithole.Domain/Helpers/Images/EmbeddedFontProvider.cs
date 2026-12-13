using Rabbithole.Domain.Interfaces.Helpers.Images;
using SkiaSharp;

namespace Rabbithole.Domain.Helpers.Images
{
    /// <summary>Loads the fonts embedded from Assets/Fonts once; the typefaces never change, so one instance serves every request</summary>
    public sealed class EmbeddedFontProvider : IFontProvider, IDisposable
    {
        public SKTypeface Heading { get; } = Load("BricolageGrotesque_800ExtraBold.ttf");
        public SKTypeface BodySemiBold { get; } = Load("Inter_600SemiBold.ttf");
        public SKTypeface BodyMedium { get; } = Load("Inter_500Medium.ttf");
        public SKTypeface Mono { get; } = Load("JetBrainsMono_500Medium.ttf");

        public void Dispose()
        {
            Heading.Dispose();
            BodySemiBold.Dispose();
            BodyMedium.Dispose();
            Mono.Dispose();
        }

        private static SKTypeface Load(string fileName)
        {
            var assembly = typeof(EmbeddedFontProvider).Assembly;
            using var stream = assembly.GetManifestResourceStream($"Rabbithole.Domain.Assets.Fonts.{fileName}")
                ?? throw new InvalidOperationException($"The font {fileName} isn't embedded in {assembly.GetName().Name}");

            return SKTypeface.FromStream(stream)
                ?? throw new InvalidOperationException($"The embedded font {fileName} couldn't be read");
        }
    }
}
