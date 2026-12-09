namespace Rabbithole.Domain.DTOs.Audiobooks.Requests
{
    /// <summary>Where a chunk goes; the chunk itself is the request body</summary>
    public class UploadAudiobookChunkRequest
    {
        public required Guid UploadId { get; set; }

        public required int FileIndex { get; set; }

        /// <summary>Must be how much of the file has arrived so far: chunks go in order</summary>
        public required long Offset { get; set; }
    }
}
