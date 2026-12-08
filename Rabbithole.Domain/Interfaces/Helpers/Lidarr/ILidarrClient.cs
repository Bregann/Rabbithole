using Rabbithole.Domain.DTOs.Lidarr;

namespace Rabbithole.Domain.Interfaces.Helpers.Lidarr
{
    /// <summary>
    /// Lidarr's v1 API, authenticated with the X-Api-Key header. Calling it without the LidarrUrl setting is a missing
    /// configuration (check <see cref="IsConfigured"/> first); an unreachable server or an unexpected reply throws
    /// ExternalServiceException.
    /// </summary>
    public interface ILidarrClient
    {
        /// <summary>False until the LidarrUrl and LidarrApiKey settings are added</summary>
        bool IsConfigured { get; }

        /// <summary>Lidarr's own web page for the artist, at the LidarrUrl setting's address; null when there's no Lidarr to link to</summary>
        string? GetArtistPageUrl(string foreignArtistId);

        /// <summary>Artists MusicBrainz has under this name (or "lidarr:{mbid}"), whether or not Lidarr has them</summary>
        Task<LidarrArtist[]> LookupArtists(string term);

        /// <summary>Albums MusicBrainz has matching the text (or "lidarr:{mbid}"), each with its artist</summary>
        Task<LidarrAlbum[]> LookupAlbums(string term);

        /// <summary>The artist in Lidarr, or null when Lidarr doesn't have them</summary>
        Task<LidarrArtist?> GetArtist(int artistId);

        /// <summary>The artist in Lidarr with this MusicBrainz id, or null when Lidarr doesn't have them</summary>
        Task<LidarrArtist?> GetArtistByForeignId(string foreignArtistId);

        /// <summary>The album in Lidarr with this MusicBrainz release group id, or null when Lidarr doesn't have it</summary>
        Task<LidarrAlbum?> GetAlbumByForeignId(string foreignAlbumId);

        /// <summary>The albums Lidarr still has out of these ids, with their file counts</summary>
        Task<LidarrAlbum[]> GetAlbums(int[] albumIds);

        /// <summary>Every album Lidarr knows for the artist (monitored or not, as its metadata profile allows), with their file counts</summary>
        Task<LidarrAlbum[]> GetArtistAlbums(int artistId);

        /// <summary>Adds an artist (a lookup result with its profiles, root folder and add options) and returns Lidarr's copy</summary>
        Task<LidarrArtist> AddArtist(LidarrArtist artist);

        /// <summary>Adds an album (a lookup result whose artist carries its profiles and root folder), adding the artist too if needed</summary>
        Task<LidarrAlbum> AddAlbum(LidarrAlbum album);

        Task SetAlbumsMonitored(int[] albumIds, bool monitored);

        /// <summary>Changes only the artist's monitoring; monitorNewItems (all, none or new) stays as it is when null</summary>
        Task SetArtistMonitored(int artistId, bool monitored, string? monitorNewItems);

        /// <summary>Starts Lidarr's automatic search for these albums</summary>
        Task SearchAlbums(int[] albumIds);

        /// <summary>Lidarr's interactive search for an album: every indexer's results with Lidarr's verdict on each. Slow</summary>
        Task<LidarrRelease[]> GetReleases(int albumId);

        /// <summary>Sends a release from a recent interactive search to the download client. False when Lidarr no longer has it cached</summary>
        Task<bool> GrabRelease(string guid, int indexerId);

        /// <summary>Everything in Lidarr's download queue</summary>
        Task<LidarrQueueRecord[]> GetQueue();

        /// <summary>The album's history, newest first</summary>
        Task<LidarrHistoryRecord[]> GetAlbumHistory(int artistId, int albumId);

        Task<LidarrRootFolder[]> GetRootFolders();
        Task<LidarrProfile[]> GetQualityProfiles();
        Task<LidarrProfile[]> GetMetadataProfiles();
    }
}
