using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Radio;

namespace Rabbithole.Domain.Extensions
{
    public static class RadioSongFilterExtensions
    {
        /// <summary>Whether radio or a station may play the song: not blocked, and not live when live songs are skipped</summary>
        public static bool Allows(this RadioSongFilter filter, NavidromeSong song) =>
            !filter.Blocklist.IsBlocked(song) && !(filter.SkipLiveSongs && song.IsLiveRecording());
    }
}
