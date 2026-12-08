using Rabbithole.Domain.DTOs.Requests;

namespace Rabbithole.Domain.Interfaces.Helpers.Lidarr
{
    /// <summary>
    /// The quality profile, metadata profile and root folder for artists Rabbithole adds: the settings when they're there,
    /// otherwise the first root folder and its default profiles (or Lidarr's first profiles)
    /// </summary>
    public interface ILidarrAddDefaultsHelper
    {
        Task<LidarrAddDefaults> GetDefaults();
    }
}
