using SkiaSharp;

namespace Rabbithole.Domain.Interfaces.Helpers.Images
{
    /// <summary>Draws the Rabbithole mark ("rabbit in the hole"), the same drawing as the app's Logo component</summary>
    public interface IRabbitholeLogoPainter
    {
        /// <summary>Draws the logo as a square of the given size with its top left corner at (x, y)</summary>
        void Draw(SKCanvas canvas, float x, float y, float size);
    }
}
