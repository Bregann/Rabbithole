using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    public interface IRequestCreateService
    {
        /// <summary>Adds the album to Lidarr (its artist too, monitoring nothing else) and monitors it; searches too unless a release will be chosen</summary>
        Task<Result<RequestAlbumDto>> RequestAlbum(RequestAlbumRequest request);

        /// <summary>Adds the artist to Lidarr, monitoring and searching for their latest album</summary>
        Task<Result<RequestArtistDto>> RequestArtist(RequestArtistRequest request);
    }
}
