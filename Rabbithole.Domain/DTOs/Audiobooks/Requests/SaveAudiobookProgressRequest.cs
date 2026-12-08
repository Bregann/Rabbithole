namespace Rabbithole.Domain.DTOs.Audiobooks.Requests
{
    public class SaveAudiobookProgressRequest
    {
        /// <summary>The part playing, as its media id (bookpart-40)</summary>
        public required string PartId { get; set; }

        /// <summary>Within that part</summary>
        public required int PositionSeconds { get; set; }
    }
}
