namespace Rabbithole.Domain.DTOs.Audiobooks
{
    /// <summary>One of a book's files, as it will be stored. Internal only</summary>
    public class AudiobookMetadataFile
    {
        public required string RelativePath { get; init; }
        public required string Title { get; init; }
        public required int DurationSeconds { get; init; }
        public required string ContentType { get; init; }
        public required long SizeBytes { get; init; }
    }
}
