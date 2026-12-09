namespace Rabbithole.Domain.DTOs.Audiobooks.Responses
{
    public class CompleteAudiobookUploadDto
    {
        /// <summary>The book in the library; null when its files were read as several books, or the scan couldn't read it</summary>
        public int? AudiobookId { get; set; }
    }
}
