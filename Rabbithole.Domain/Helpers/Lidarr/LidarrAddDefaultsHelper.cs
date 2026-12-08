using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Settings;

namespace Rabbithole.Domain.Helpers.Lidarr
{
    /// <summary>
    /// Fills in what Lidarr needs to add an artist. Each of the three can be set in the EnvironmentalSettings table; any
    /// left out comes from Lidarr: its first root folder, then that folder's default profiles, then Lidarr's first profiles.
    /// </summary>
    public class LidarrAddDefaultsHelper(ILidarrClient lidarrClient, IEnvironmentalSettingHelper environmentalSettingHelper) : ILidarrAddDefaultsHelper
    {
        public async Task<LidarrAddDefaults> GetDefaults()
        {
            var rootFolderPath = GetSetting(EnvironmentalSettingEnum.LidarrRootFolderPath);
            var qualityProfileId = int.TryParse(GetSetting(EnvironmentalSettingEnum.LidarrQualityProfileId), out var quality) && quality > 0 ? quality : (int?)null;
            var metadataProfileId = int.TryParse(GetSetting(EnvironmentalSettingEnum.LidarrMetadataProfileId), out var metadata) && metadata > 0 ? metadata : (int?)null;

            if (!string.IsNullOrWhiteSpace(rootFolderPath) && qualityProfileId != null && metadataProfileId != null)
            {
                return new LidarrAddDefaults { RootFolderPath = rootFolderPath, QualityProfileId = qualityProfileId.Value, MetadataProfileId = metadataProfileId.Value };
            }

            var rootFolders = await lidarrClient.GetRootFolders();
            var rootFolder = string.IsNullOrWhiteSpace(rootFolderPath)
                ? rootFolders.FirstOrDefault() ?? throw new InvalidOperationException("Lidarr has no root folder to put requested music in")
                : rootFolders.FirstOrDefault(x => x.Path == rootFolderPath);

            qualityProfileId ??= rootFolder?.DefaultQualityProfileId is > 0 ? rootFolder.DefaultQualityProfileId : await FirstProfile(lidarrClient.GetQualityProfiles(), "quality");
            metadataProfileId ??= rootFolder?.DefaultMetadataProfileId is > 0 ? rootFolder.DefaultMetadataProfileId : await FirstProfile(lidarrClient.GetMetadataProfiles(), "metadata");

            return new LidarrAddDefaults
            {
                RootFolderPath = string.IsNullOrWhiteSpace(rootFolderPath) ? rootFolder!.Path : rootFolderPath,
                QualityProfileId = qualityProfileId.Value,
                MetadataProfileId = metadataProfileId.Value
            };
        }

        private static async Task<int> FirstProfile(Task<LidarrProfile[]> profiles, string kind)
        {
            return (await profiles).FirstOrDefault()?.Id
                ?? throw new InvalidOperationException($"Lidarr has no {kind} profile to give requested artists");
        }

        /// <summary>All three are optional, so they may not be in the table at all</summary>
        private string? GetSetting(EnvironmentalSettingEnum key)
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(key);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
