namespace Rabbithole.Domain.DTOs.Audiobooks
{
    /// <summary>A staged file and the name it's saved under in the book's folder</summary>
    public class StagedUploadFile
    {
        public required int Index { get; set; }
        public required string FileName { get; set; }
    }
}
