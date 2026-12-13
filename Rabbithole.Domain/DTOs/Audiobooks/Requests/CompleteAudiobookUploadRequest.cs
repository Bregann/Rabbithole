namespace Rabbithole.Domain.DTOs.Audiobooks.Requests
{
    public class CompleteAudiobookUploadRequest
    {
        public required Guid UploadId { get; set; }
    }
}
