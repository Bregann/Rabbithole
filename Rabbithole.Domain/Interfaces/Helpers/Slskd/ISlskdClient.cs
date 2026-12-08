using Rabbithole.Domain.DTOs.Slskd;

namespace Rabbithole.Domain.Interfaces.Helpers.Slskd
{
    /// <summary>
    /// slskd's API (/api/v0), authenticated with the X-API-Key header. An unreachable slskd or an unexpected reply throws
    /// ExternalServiceException.
    /// </summary>
    public interface ISlskdClient
    {
        /// <summary>False until the SlskdUrl and SlskdApiKey settings are added</summary>
        bool IsConfigured { get; }

        Task<SlskdServerState> GetServerState();

        /// <summary>Asks slskd to connect (or to retry now if it's already trying). False when the API key isn't allowed to</summary>
        Task<bool> Connect();
    }
}
