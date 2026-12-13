using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    public interface IReleaseSearchService
    {
        /// <summary>Lidarr's interactive search for a requested album, scored and best first, with one recommended</summary>
        Task<Result<GetReleasesDto>> GetReleases(int requestId);

        /// <summary>Has Lidarr download the chosen release</summary>
        Task<Result> GrabRelease(GrabReleaseRequest request);
    }
}
