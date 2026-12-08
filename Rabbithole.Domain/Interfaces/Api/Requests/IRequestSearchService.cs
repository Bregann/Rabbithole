using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    public interface IRequestSearchService
    {
        /// <summary>Artists and albums to request, found through Lidarr's MusicBrainz lookup and marked when already had</summary>
        Task<Result<SearchRequestablesDto>> Search(string query);

        /// <summary>
        /// The album to request for a song the library doesn't have (Lidarr downloads whole albums). When the album isn't
        /// known it's looked up on Deezer; the matching album comes first.
        /// </summary>
        Task<Result<SearchSongAlbumDto>> SearchSongAlbum(string artistName, string songTitle, string? albumTitle);
    }
}
