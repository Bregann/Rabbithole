using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.Interfaces.Helpers.Settings
{
    public interface IEnvironmentalSettingHelper
    {
        Task LoadEnvironmentalSettings();
        string GetEnvironmentalSettingValue(EnvironmentalSettingEnum key);
        Task<bool> UpdateEnvironmentalSettingValue(EnvironmentalSettingEnum key, string newValue);
    }
}
