namespace Rabbithole.Domain.Interfaces.Helpers.Audiobooks
{
    public interface IAudiobookPathHelper
    {
        /// <summary>The audiobooks folder from the AudiobooksPath setting, or null when audiobooks aren't set up</summary>
        string? GetRootPath();

        /// <summary>A stored relative path as a full path, or null when it would land outside the audiobooks folder</summary>
        string? ResolvePath(string relativePath);
    }
}
