using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Player.Responses
{
    public class GetPlayQueueDto
    {
        public SongItem[] Songs { get; set; } = [];
        public string? CurrentSongId { get; set; }
        public required long PositionMs { get; set; }

        /// <summary>When it was last saved, so a device can tell whether its own copy is the newer one. Null when nothing is saved</summary>
        public DateTime? ChangedAt { get; set; }
    }
}
