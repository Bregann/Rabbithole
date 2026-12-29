using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.Interfaces.Helpers.Navidrome
{
    /// <summary>
    /// Talks to Navidrome's Subsonic API as one user. "Not found" comes back as null (or false); an unreachable
    /// server or an unexpected reply throws ExternalServiceException.
    /// </summary>
    public interface INavidromeClient
    {
        /// <summary>False when Navidrome rejects the username or password</summary>
        Task<bool> Ping(NavidromeCredentials credentials);

        Task<NavidromeScanStatus> GetScanStatus(NavidromeCredentials credentials);

        /// <summary>
        /// Starts a scan for new and changed files; it's running (or already done) when this returns. False when the user
        /// isn't a Navidrome admin
        /// </summary>
        Task<bool> StartScan(NavidromeCredentials credentials);

        Task<NavidromeAlbum[]> GetAlbumList(NavidromeCredentials credentials, string type, int size, int offset);
        Task<NavidromeAlbum[]> GetAlbumsByGenre(NavidromeCredentials credentials, string genre, int size, int offset);

        /// <summary>Albums released between the two years (inclusive), oldest first</summary>
        Task<NavidromeAlbum[]> GetAlbumsByYear(NavidromeCredentials credentials, int fromYear, int toYear, int size, int offset);

        Task<NavidromeGenre[]> GetGenres(NavidromeCredentials credentials);

        /// <summary>One page of the songs tagged with the genre. Empty when the genre doesn't exist</summary>
        Task<NavidromeSong[]> GetSongsByGenre(NavidromeCredentials credentials, string genre, int count, int offset);
        Task<NavidromeAlbum?> GetAlbum(NavidromeCredentials credentials, string albumId);
        Task<NavidromeArtist[]> GetArtists(NavidromeCredentials credentials);
        Task<NavidromeArtist?> GetArtist(NavidromeCredentials credentials, string artistId);
        Task<NavidromeSong[]> GetRandomSongs(NavidromeCredentials credentials, int size);

        /// <summary>Random songs narrowed to a genre and/or a range of release years; null leaves that filter off</summary>
        Task<NavidromeSong[]> GetRandomSongs(NavidromeCredentials credentials, int size, string? genre, int? fromYear, int? toYear);
        Task<NavidromeSong?> GetSong(NavidromeCredentials credentials, string songId);

        /// <summary>
        /// The song's lyrics (OpenSubsonic getLyricsBySongId): embedded or from a .lrc file beside it, possibly several (languages,
        /// synced and not). Empty when it has none; null when Navidrome doesn't know the song
        /// </summary>
        Task<NavidromeStructuredLyrics[]?> GetLyrics(NavidromeCredentials credentials, string songId);

        /// <summary>
        /// Songs by similar artists, from Navidrome's metadata agents (Last.fm). Takes a song, album or artist id.
        /// Empty when Navidrome knows none, or doesn't know the id
        /// </summary>
        Task<NavidromeSong[]> GetSimilarSongs(NavidromeCredentials credentials, string id, int count);
        Task<NavidromeSearchResult> GetStarred(NavidromeCredentials credentials);
        Task<NavidromeSearchResult> Search(NavidromeCredentials credentials, string query, int artistCount, int albumCount, int songCount);

        /// <summary>One page of every song the user can see. Empty past the last one</summary>
        Task<NavidromeSong[]> GetSongs(NavidromeCredentials credentials, int count, int offset);

        /// <summary>Star or unstar one song, album or artist. False when the id doesn't exist</summary>
        Task<bool> SetStarred(NavidromeCredentials credentials, string id, bool starred);

        Task<NavidromePlaylist[]> GetPlaylists(NavidromeCredentials credentials);
        Task<NavidromePlaylist?> GetPlaylist(NavidromeCredentials credentials, string playlistId);
        Task<NavidromePlaylist?> CreatePlaylist(NavidromeCredentials credentials, string name, string[] songIds);

        /// <summary>Replaces every song in the playlist, in order (Subsonic has no reorder call)</summary>
        Task<bool> ReplacePlaylistSongs(NavidromeCredentials credentials, string playlistId, string[] songIds);

        Task<bool> UpdatePlaylist(NavidromeCredentials credentials, string playlistId, string? name, string[] songIdsToAdd, int[] songIndexesToRemove);
        Task<bool> DeletePlaylist(NavidromeCredentials credentials, string playlistId);

        /// <summary>Tells Navidrome a song started (submission false) or was listened to (true); Navidrome forwards it to ListenBrainz</summary>
        Task<bool> Scrobble(NavidromeCredentials credentials, string songId, bool submission);

        Task<NavidromePlayQueue?> GetPlayQueue(NavidromeCredentials credentials);
        Task SavePlayQueue(NavidromeCredentials credentials, string[] songIds, string? currentSongId, long positionMs);

        Task<NavidromeBinaryResponse?> GetCoverArt(NavidromeCredentials credentials, string coverArtId, int size);

        /// <param name="maxBitRate">0 for the original file</param>
        /// <param name="format">null for the original format</param>
        /// <param name="range">The caller's Range header, passed through so seeking works</param>
        Task<NavidromeBinaryResponse?> Stream(NavidromeCredentials credentials, string songId, int maxBitRate, string? format, string? range);
    }
}
