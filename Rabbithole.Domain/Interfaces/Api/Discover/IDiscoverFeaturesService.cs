using Rabbithole.Domain.DTOs.Discover.Responses;

namespace Rabbithole.Domain.Interfaces.Api.Discover
{
    public interface IDiscoverFeaturesService
    {
        /// <summary>Which of the optional discovery services are set up, so the app only shows what works</summary>
        GetDiscoverFeaturesDto GetFeatures();
    }
}
