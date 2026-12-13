using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Images;

namespace Rabbithole.Domain.Helpers.Audiobooks
{
    public class AudiobookUploadVerifier(IAudioTagReader audioTagReader, IImageResizeHelper imageResizeHelper) : IAudiobookUploadVerifier
    {
        public bool IsAudio(string path) => audioTagReader.Read(path) != null;

        public bool IsImage(string path) => imageResizeHelper.ResizeToSquareJpeg(File.ReadAllBytes(path), 16) != null;
    }
}
