using Rabbithole.Domain.DTOs.ListenBrainz;

namespace Rabbithole.Domain.Interfaces.Helpers.ListenBrainz
{
    /// <summary>
    /// ListenBrainz's public API. Needs no key: everything Rabbithole reads (generated playlists, listening stats, listens) is public.
    /// "Not found" comes back as null (or false); an unreachable server or an unexpected reply throws ExternalServiceException.
    /// </summary>
    public interface IListenBrainzClient
    {
        Task<bool> UserExists(string username);

        /// <summary>The playlists ListenBrainz generated for the user, newest first and without their tracks. Null when the user doesn't exist</summary>
        Task<ListenBrainzPlaylist[]?> GetCreatedForPlaylists(string username, int count);

        /// <summary>One playlist with its tracks. Null when it doesn't exist</summary>
        Task<ListenBrainzPlaylist?> GetPlaylist(string playlistId);

        /// <summary>
        /// The user's most played artists in the range (see ListenBrainzStatsRange). Empty until ListenBrainz has
        /// calculated them; null when the user doesn't exist
        /// </summary>
        Task<ListenBrainzArtistStat[]?> GetTopArtists(string username, string range, int count);

        /// <summary>
        /// Up to count of the user's listens from before the given time, newest first (ListenBrainz returns at most 1000 at
        /// once). Null when the user doesn't exist
        /// </summary>
        Task<ListenBrainzListen[]?> GetListens(string username, DateTime before, int count);
    }
}
