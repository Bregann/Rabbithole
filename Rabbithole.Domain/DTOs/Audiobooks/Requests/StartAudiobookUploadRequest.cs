using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Audiobooks.Requests
{
    public class StartAudiobookUploadRequest
    {
        /// <summary>With the author, names the book's folder (Author/Title); the files' own tags win for what's shown</summary>
        [MaxLength(500)]
        public required string Title { get; set; }

        [MaxLength(500)]
        public required string Author { get; set; }

        /// <summary>The audio files in order, and at most one cover image</summary>
        public required StartAudiobookUploadFileItem[] Files { get; set; } = [];
    }

    public class StartAudiobookUploadFileItem
    {
        [MaxLength(1000)]
        public required string FileName { get; set; }

        public required long SizeBytes { get; set; }
    }
}
