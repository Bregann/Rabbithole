using Rabbithole.Domain.DTOs.Audiobooks;

namespace Rabbithole.Domain.Interfaces.Helpers.Audiobooks
{
    public interface IAudiobookMetadataReader
    {
        /// <summary>The book its files describe. Null when none of its files can be read</summary>
        AudiobookMetadata? Read(AudiobookFolder folder);
    }
}
