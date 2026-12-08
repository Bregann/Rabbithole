using Rabbithole.Domain.DTOs.AudioTags;

namespace Rabbithole.Domain.Interfaces.Helpers.Audiobooks
{
    public interface IAudioTagReader
    {
        /// <summary>The file's tags, length and chapters. Null when it can't be read as audio</summary>
        AudioFileTags? Read(string path);
    }
}
