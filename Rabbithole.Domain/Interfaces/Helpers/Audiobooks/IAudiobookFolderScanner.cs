using Rabbithole.Domain.DTOs.Audiobooks;

namespace Rabbithole.Domain.Interfaces.Helpers.Audiobooks
{
    public interface IAudiobookFolderScanner
    {
        /// <summary>Every book in the folder: each folder with audio files in it is one book</summary>
        AudiobookFolder[] FindBooks(string rootPath);
    }
}
