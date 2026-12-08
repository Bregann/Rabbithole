using Rabbithole.Domain.DTOs.Feedback;
using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.Extensions
{
    public static class BlocklistExtensions
    {
        /// <summary>How a song is known across albums and services: its normalised artist and title</summary>
        public static string ToSongMatchKey(string? artist, string title) => $"{(artist ?? "").NormaliseArtistName()}|{title.NormaliseTitle()}";

        /// <summary>The song itself, a copy of it on another album, or anything by its artist</summary>
        public static bool IsBlocked(this Blocklist blocklist, NavidromeSong song) =>
            blocklist.SongIds.Contains(song.Id)
            || blocklist.SongKeys.Contains(ToSongMatchKey(song.Artist, song.Title))
            || blocklist.IsArtistBlocked(song.ArtistId, song.Artist);

        /// <summary>
        /// By Navidrome id, or by name for artists that come from elsewhere (ListenBrainz). A credit such as
        /// "Air &amp; Beth Hirsch" counts when any artist in it is blocked
        /// </summary>
        public static bool IsArtistBlocked(this Blocklist blocklist, string? artistId, string? artistName)
        {
            if (artistId != null && blocklist.ArtistIds.Contains(artistId))
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(artistName) || blocklist.ArtistNames.Count == 0)
            {
                return false;
            }

            return blocklist.ArtistNames.Contains(artistName.NormaliseArtistName())
                || artistName.SplitArtistCredit().Any(x => blocklist.ArtistNames.Contains(x.NormaliseArtistName()));
        }

        /// <summary>A song known only by its name, such as a ListenBrainz track the library doesn't have</summary>
        public static bool IsSongBlocked(this Blocklist blocklist, string? artistName, string title) =>
            blocklist.SongKeys.Contains(ToSongMatchKey(artistName, title)) || blocklist.IsArtistBlocked(null, artistName);
    }
}
