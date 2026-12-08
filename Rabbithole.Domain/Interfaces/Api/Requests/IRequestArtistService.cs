using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    /// <summary>An artist's page in requests: their discography as Lidarr has it, and monitoring their new releases</summary>
    public interface IRequestArtistService
    {
        /// <summary>The artist and their albums. An artist Lidarr doesn't have yet is added, monitoring nothing, so it lists their albums</summary>
        Task<Result<GetRequestArtistDto>> GetArtist(string foreignArtistId);

        /// <summary>Has Lidarr monitor the artist and grab their new releases. It only ever turns monitoring on</summary>
        Task<Result> MonitorArtist(MonitorArtistRequest request);
    }
}
