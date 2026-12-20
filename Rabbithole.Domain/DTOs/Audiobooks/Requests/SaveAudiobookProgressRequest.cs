namespace Rabbithole.Domain.DTOs.Audiobooks.Requests
{
    public class SaveAudiobookProgressRequest
    {
        /// <summary>The part playing, as its media id (bookpart-40)</summary>
        public required string PartId { get; set; }

        /// <summary>Within that part</summary>
        public required int PositionSeconds { get; set; }

        /// <summary>
        /// When the place was reached, for one kept on a device without a connection and sent later: it's ignored if the
        /// book's place has moved on since (listened to on another device). Null for a place sent as it's reached
        /// </summary>
        public DateTime? ListenedAt { get; set; }
    }
}
