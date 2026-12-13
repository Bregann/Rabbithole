using Rabbithole.Domain.DTOs.WrapUp;

namespace Rabbithole.Domain.Interfaces.Helpers.WrapUp
{
    /// <summary>Draws the wrap-up's share image: a story-sized (1080 by 1920) PNG</summary>
    public interface IWrapUpImageRenderer
    {
        /// <summary>The image as PNG bytes</summary>
        byte[] Render(WrapUpImageContent content);
    }
}
