using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Remote.Requests
{
    /// <summary>What a device is playing, sent whenever that changes (song, play/pause, a seek, volume)</summary>
    public class UpdateDeviceStateRequest
    {
        public SongItem? CurrentSong { get; set; }
        public required bool IsPlaying { get; set; }

        /// <summary>Where the song had got to when this was sent; other devices count on from it while it plays</summary>
        public required double PositionSeconds { get; set; }

        /// <summary>0 to 1</summary>
        public required double Volume { get; set; }
    }
}
