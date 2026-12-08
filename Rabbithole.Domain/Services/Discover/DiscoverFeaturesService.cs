using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.Interfaces.Api.Discover;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Slskd;

namespace Rabbithole.Domain.Services.Discover
{
    public class DiscoverFeaturesService(IDeezerClient deezerClient, ILidarrClient lidarrClient, ISlskdClient slskdClient) : IDiscoverFeaturesService
    {
        public GetDiscoverFeaturesDto GetFeatures()
        {
            return new GetDiscoverFeaturesDto
            {
                GraphEnabled = deezerClient.IsConfigured,
                RequestsEnabled = lidarrClient.IsConfigured,
                SoulseekStatusEnabled = slskdClient.IsConfigured
            };
        }
    }
}
