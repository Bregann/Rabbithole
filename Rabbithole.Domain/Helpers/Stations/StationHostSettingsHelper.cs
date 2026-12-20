using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Settings;
using Rabbithole.Domain.Interfaces.Helpers.Stations;

namespace Rabbithole.Domain.Helpers.Stations
{
    public class StationHostSettingsHelper(IEnvironmentalSettingHelper environmentalSettingHelper) : IStationHostSettingsHelper
    {
        private const string DefaultHostName = "Dougie Burrows";
        private const string DefaultVoiceModel = "eleven_flash_v2_5";

        public bool IsHostOn() => GetVoiceId().Length > 0;

        public string GetHostName() => OrDefault(EnvironmentalSettingEnum.StationHostName, DefaultHostName);

        public string GetVoiceId() => GetOptionalSetting(EnvironmentalSettingEnum.ElevenLabsVoiceId);

        public string GetVoiceModelId() => OrDefault(EnvironmentalSettingEnum.ElevenLabsModelId, DefaultVoiceModel);

        // Only the v3 and v4 models act out tags; the older ones read them aloud
        private static readonly string[] _audioTagModels = ["eleven_v3", "eleven_v4"];

        public bool VoiceTakesAudioTags() => _audioTagModels.Any(x => GetVoiceModelId().StartsWith(x, StringComparison.OrdinalIgnoreCase));

        public HostLineWriterKind GetWriter()
        {
            return Enum.TryParse<HostLineWriterKind>(GetOptionalSetting(EnvironmentalSettingEnum.StationHostWriter), true, out var writer)
                ? writer
                : HostLineWriterKind.Claude;
        }

        public string GetOptionalSetting(EnvironmentalSettingEnum key)
        {
            try
            {
                return environmentalSettingHelper.GetEnvironmentalSettingValue(key).Trim();
            }
            catch (KeyNotFoundException)
            {
                return "";
            }
        }

        private string OrDefault(EnvironmentalSettingEnum key, string fallback)
        {
            var value = GetOptionalSetting(key);
            return value.Length > 0 ? value : fallback;
        }
    }
}
