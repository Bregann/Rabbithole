using Rabbithole.Domain.DTOs.Requests.Responses;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    public interface IRequestListService
    {
        /// <summary>The signed-in user's requests with their status in Lidarr, and what's left of this week's limit</summary>
        Task<GetRequestsDto> GetRequests();
    }
}
