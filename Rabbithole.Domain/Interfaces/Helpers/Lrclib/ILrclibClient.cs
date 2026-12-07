using Rabbithole.Domain.DTOs.Lrclib;

namespace Rabbithole.Domain.Interfaces.Helpers.Lrclib
{
    public interface ILrclibClient
    {
        /// <summary>
        /// LRCLIB's lyrics for the song, matched on title, artist, album and length (within a couple of seconds).
        /// Null when the LrclibUrl setting isn't there, or LRCLIB doesn't know the song
        /// </summary>
        Task<LrclibTrack?> GetLyrics(string artist, string title, string album, int durationSeconds);
    }
}
