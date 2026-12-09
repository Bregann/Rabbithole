namespace Rabbithole.Domain.DTOs.Audiobooks.Responses
{
    public class UploadAudiobookChunkDto
    {
        /// <summary>How much of the file has arrived, where the next chunk starts</summary>
        public required long ReceivedBytes { get; set; }
    }
}
