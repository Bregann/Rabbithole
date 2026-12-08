using Rabbithole.Domain.DTOs.Deezer;

namespace Rabbithole.Domain.Interfaces.Helpers.Deezer
{
    /// <summary>
    /// Deezer's public API (no key). Errors arrive as HTTP 200 with an "error" object: "no data" is null here, anything
    /// else (and an unreachable Deezer) throws ExternalServiceException.
    /// </summary>
    public interface IDeezerClient
    {
        /// <summary>False until the DeezerUrl setting is added</summary>
        bool IsConfigured { get; }

        Task<DeezerArtist[]> SearchArtists(string name, int limit);

        /// <summary>Tracks matching an artist and title, best match first, each with its album</summary>
        Task<DeezerTrack[]> SearchTracks(string artistName, string title, int limit);
        Task<DeezerArtist?> GetArtist(long artistId);

        /// <summary>Artists Deezer's listeners also like, closest first. Null for an unknown artist</summary>
        Task<DeezerArtist[]?> GetRelatedArtists(long artistId, int limit);

        /// <summary>The artist's most played tracks. Null for an unknown artist</summary>
        Task<DeezerTrack[]?> GetTopTracks(long artistId, int limit);

        /// <summary>The track's 30-second preview, from a freshly signed link. Null when the track or its preview doesn't exist</summary>
        Task<DeezerPreview?> GetPreview(long trackId);
    }
}
