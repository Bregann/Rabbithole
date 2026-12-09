namespace Rabbithole.Domain.DTOs.Audiobooks
{
    /// <summary>One audio file found in a book's folder. Internal only</summary>
    public class AudiobookFolderFile
    {
        /// <summary>Relative to the audiobooks folder, with forward slashes</summary>
        public required string RelativePath { get; init; }
        public required string FullPath { get; init; }
        public required long SizeBytes { get; init; }
        public required DateTime ModifiedAt { get; init; }
    }
}
