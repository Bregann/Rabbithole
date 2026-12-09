namespace Rabbithole.Domain.DTOs.Audiobooks
{
    /// <summary>A book as its folder and its files' tags describe it, ready to store. Internal only</summary>
    public class AudiobookMetadata
    {
        public required string Title { get; init; }
        public string? Author { get; init; }
        public string? Narrator { get; init; }
        public string? Description { get; init; }
        public int? Year { get; init; }
        public required AudiobookMetadataFile[] Files { get; init; }
        public required AudiobookMetadataChapter[] Chapters { get; init; }

        /// <summary>The cover as found (any size and format), or null</summary>
        public byte[]? Cover { get; init; }
    }
}
