using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.Interfaces.Helpers.Stations
{
    /// <summary>The station host's settings, with their defaults. Every one of them is optional</summary>
    public interface IStationHostSettingsHelper
    {
        /// <summary>The host talks once a voice is chosen (ElevenLabsVoiceId); until then stations are just music</summary>
        bool IsHostOn();

        string GetHostName();

        /// <summary>Empty when the host is off</summary>
        string GetVoiceId();

        string GetVoiceModelId();

        /// <summary>Whether the voice model takes audio tags such as [laughs] (the eleven_v3 and eleven_v4 models do, eleven_v4_turbo included)</summary>
        bool VoiceTakesAudioTags();

        HostLineWriterKind GetWriter();

        /// <summary>The setting's value, or empty when it isn't in the table</summary>
        string GetOptionalSetting(EnvironmentalSettingEnum key);
    }
}
