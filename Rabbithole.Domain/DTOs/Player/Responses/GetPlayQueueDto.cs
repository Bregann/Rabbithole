using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Player.Responses
{
    public class GetPlayQueueDto
    {
        public SongItem[] Songs { get; set; } = [];
        public string? CurrentSongId { get; set; }
        public required long PositionMs { get; set; }
    }
}
