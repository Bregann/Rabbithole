using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.Extensions
{
    public static class SongOrderExtensions
    {
        /// <summary>
        /// Plays the next song by a different artist where there is one, otherwise keeps the order. Similar songs bunch up
        /// by artist (a song sounds most like the rest of its album), and a station shouldn't play one artist twice in a row
        /// </summary>
        public static NavidromeSong[] SpreadOutArtists(this IReadOnlyList<NavidromeSong> songs)
        {
            if (songs.Count == 0)
            {
                return [];
            }

            List<NavidromeSong> waiting = [.. songs.Skip(1)];
            List<NavidromeSong> spread = [songs[0]];

            while (waiting.Count > 0)
            {
                var lastArtist = spread[^1].Artist;
                var next = waiting.FirstOrDefault(x => !string.Equals(x.Artist, lastArtist, StringComparison.OrdinalIgnoreCase)) ?? waiting[0];

                spread.Add(next);
                waiting.Remove(next);
            }

            return [.. spread];
        }
    }
}
