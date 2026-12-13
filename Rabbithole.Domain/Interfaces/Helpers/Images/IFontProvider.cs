using SkiaSharp;

namespace Rabbithole.Domain.Interfaces.Helpers.Images
{
    /// <summary>The app's fonts, bundled into the API for the images it draws: the container has no fonts of its own</summary>
    public interface IFontProvider
    {
        /// <summary>Bricolage Grotesque ExtraBold, the app's headings</summary>
        SKTypeface Heading { get; }

        /// <summary>Inter SemiBold</summary>
        SKTypeface BodySemiBold { get; }

        /// <summary>Inter Medium</summary>
        SKTypeface BodyMedium { get; }

        /// <summary>JetBrains Mono Medium, the app's labels</summary>
        SKTypeface Mono { get; }
    }
}
