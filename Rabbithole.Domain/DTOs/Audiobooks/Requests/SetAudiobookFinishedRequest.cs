namespace Rabbithole.Domain.DTOs.Audiobooks.Requests
{
    public class SetAudiobookFinishedRequest
    {
        public required int AudiobookId { get; set; }
        public required bool IsFinished { get; set; }
    }
}
