using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    public interface IRequestSearchService
    {
        /// <summary>Artists and albums to request, found through Lidarr's MusicBrainz lookup and marked when already had</summary>
        Task<Result<SearchRequestablesDto>> Search(string query);
    }
}
