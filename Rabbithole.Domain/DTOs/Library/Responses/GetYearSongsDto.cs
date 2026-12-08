using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetYearSongsDto
    {
        /// <summary>Oldest first, then by artist, album and track</summary>
        public SongItem[] Songs { get; set; } = [];

        /// <summary>
        /// True when the years hold more songs than one request returns, so Songs is a random selection of them.
        /// Subsonic can only list songs by year through getRandomSongs
        /// </summary>
        public required bool IsSample { get; set; }
    }
}
