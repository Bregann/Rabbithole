namespace Rabbithole.Domain.Interfaces.Helpers.Images
{
    public interface IImageResizeHelper
    {
        /// <summary>A square JPEG of the given size, cropped from the middle. Null when the data isn't an image</summary>
        byte[]? ResizeToSquareJpeg(byte[] data, int size);
    }
}
