namespace Rabbithole.Domain.DTOs.Player.Requests
{
    public class SavePlayQueueRequest
    {
        public string[] SongIds { get; set; } = [];
        public string? CurrentSongId { get; set; }
        public required long PositionMs { get; set; }
    }
}
