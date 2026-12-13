using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    public interface ISoulseekStatusService
    {
        /// <summary>Whether slskd is connected to Soulseek; NotConfigured without the slskd settings</summary>
        Task<GetSoulseekStatusDto> GetStatus();

        /// <summary>Asks slskd to connect again</summary>
        Task<Result> Reconnect();
    }
}
