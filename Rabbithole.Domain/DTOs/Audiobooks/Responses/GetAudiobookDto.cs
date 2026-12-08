using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Audiobooks.Responses
{
    public class GetAudiobookDto
    {
        public required int Id { get; set; }
        public required string Title { get; set; }
        public string? Author { get; set; }
        public string? Narrator { get; set; }
        public string? Description { get; set; }
        public int? Year { get; set; }
        public string? CoverArtId { get; set; }
        public required int DurationSeconds { get; set; }
        public required int ListenedSeconds { get; set; }
        public required bool IsFinished { get; set; }

        /// <summary>The part to resume from, and where in it. Null when the book hasn't been started or is finished</summary>
        public string? ResumePartId { get; set; }

        public required int ResumePositionSeconds { get; set; }

        /// <summary>The book's files, in order, ready to queue</summary>
        public SongItem[] Parts { get; set; } = [];

        public AudiobookChapterItem[] Chapters { get; set; } = [];
    }

    public class AudiobookChapterItem
    {
        public required string Title { get; set; }

        /// <summary>The part it's in, and where it starts in that part</summary>
        public required string PartId { get; set; }

        public required int StartSeconds { get; set; }

        /// <summary>Where it starts in the whole book</summary>
        public required int BookStartSeconds { get; set; }

        public required int DurationSeconds { get; set; }
    }
}
