namespace Rabbithole.Domain.DTOs.Audiobooks.Responses
{
    public class GetAudiobooksDto
    {
        /// <summary>False until the AudiobooksPath setting is added</summary>
        public required bool IsEnabled { get; set; }

        /// <summary>Started and not finished, most recently listened to first</summary>
        public AudiobookSummaryItem[] InProgress { get; set; } = [];

        /// <summary>Every book, by author then title</summary>
        public AudiobookSummaryItem[] Audiobooks { get; set; } = [];
    }

    public class AudiobookSummaryItem
    {
        public required int Id { get; set; }
        public required string Title { get; set; }
        public string? Author { get; set; }
        public string? CoverArtId { get; set; }
        public required int DurationSeconds { get; set; }

        /// <summary>How far into the whole book this user is</summary>
        public required int ListenedSeconds { get; set; }

        public required bool IsFinished { get; set; }
    }
}
