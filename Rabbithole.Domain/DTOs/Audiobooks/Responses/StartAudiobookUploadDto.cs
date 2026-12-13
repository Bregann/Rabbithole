namespace Rabbithole.Domain.DTOs.Audiobooks.Responses
{
    public class StartAudiobookUploadDto
    {
        public required Guid UploadId { get; set; }

        /// <summary>How big each chunk should be; the last one of a file can be smaller</summary>
        public required int ChunkSizeBytes { get; set; }
    }
}
