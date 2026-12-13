namespace Rabbithole.Domain.DTOs.Audiobooks
{
    /// <summary>A folder in the audiobooks folder that holds a book's audio files. Internal only</summary>
    public class AudiobookFolder
    {
        /// <summary>Relative to the audiobooks folder, with forward slashes</summary>
        public required string RelativePath { get; init; }

        /// <summary>The audio files in play order</summary>
        public required AudiobookFolderFile[] Files { get; init; }

        /// <summary>A cover.jpg (or similar) beside the audio, used when the files have no cover of their own</summary>
        public string? CoverImagePath { get; init; }
    }
}
