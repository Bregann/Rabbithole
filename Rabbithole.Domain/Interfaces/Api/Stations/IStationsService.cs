using Rabbithole.Domain.DTOs.Stations.Requests;
using Rabbithole.Domain.DTOs.Stations.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Stations
{
    public interface IStationsService
    {
        /// <summary>A batch of the station's songs with the host's breaks between them. The app asks again as it nears the end</summary>
        Task<Result<GetStationDto>> GetStation(GetStationRequest request);
    }
}
