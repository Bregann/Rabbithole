namespace Rabbithole.Domain.DTOs.Audiobooks
{
    /// <summary>One of a book's chapters, as it will be stored: its file by place in the book, its start within that file. Internal only</summary>
    public class AudiobookMetadataChapter
    {
        public required string Title { get; init; }
        public required int FileIndex { get; init; }
        public required double StartSeconds { get; init; }
        public required double DurationSeconds { get; init; }
    }
}
