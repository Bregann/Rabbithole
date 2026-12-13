namespace Rabbithole.Domain.DTOs.Audiobooks.Requests
{
    public class CancelAudiobookUploadRequest
    {
        public required Guid UploadId { get; set; }
    }
}
