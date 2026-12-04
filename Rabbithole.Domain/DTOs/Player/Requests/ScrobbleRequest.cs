namespace Rabbithole.Domain.DTOs.Player.Requests
{
    public class ScrobbleRequest
    {
        public required string SongId { get; set; }

        /// <summary>False when the song starts ("now playing"), true once it's been listened to</summary>
        public required bool Submission { get; set; }
    }
}
