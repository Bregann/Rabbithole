namespace Rabbithole.Domain.DTOs.WrapUp
{
    /// <summary>The drawn share image, ready to send as a download</summary>
    public class WrapUpImageResult
    {
        public required byte[] Content { get; set; }
        public required string ContentType { get; set; }
        public required string FileName { get; set; }
    }
}
