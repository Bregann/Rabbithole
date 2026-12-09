namespace Rabbithole.Domain.DTOs.Audiobooks.Responses
{
    /// <summary>How far an upload has got, so one interrupted part way can carry on</summary>
    public class GetAudiobookUploadDto
    {
        public required Guid UploadId { get; set; }
        public required string Title { get; set; }
        public required string Author { get; set; }
        public required AudiobookUploadFileItem[] Files { get; set; } = [];
    }

    public class AudiobookUploadFileItem
    {
        public required int Index { get; set; }
        public required string FileName { get; set; }
        public required long SizeBytes { get; set; }
        public required long ReceivedBytes { get; set; }
    }
}
