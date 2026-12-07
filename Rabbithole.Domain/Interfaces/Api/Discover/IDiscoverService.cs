using Rabbithole.Domain.DTOs.Discover.Responses;

namespace Rabbithole.Domain.Interfaces.Api.Discover
{
    public interface IDiscoverService
    {
        /// <summary>What ListenBrainz made for the user and who they've been listening to; empty until they link ListenBrainz</summary>
        Task<GetDiscoverDto> GetDiscover();
    }
}
