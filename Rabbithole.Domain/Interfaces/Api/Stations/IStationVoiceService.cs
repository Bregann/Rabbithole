using Rabbithole.Domain.DTOs.Stations;

namespace Rabbithole.Domain.Interfaces.Api.Stations
{
    /// <summary>The host's voice, kept inside the ElevenLabs plan's characters so it never runs up a bill past them</summary>
    public interface IStationVoiceService
    {
        /// <summary>
        /// Whether there's room for another line this month. Checked before a line is written, so neither the writer nor the
        /// voice is paid for once the characters run out (or can't be checked); the voice then rests until they reset
        /// </summary>
        Task<bool> CanSpeak();

        /// <summary>The line in the chosen voice. Null when the voice doesn't exist. Rests the voice if ElevenLabs says the characters are used up</summary>
        Task<HostSpeech?> Speak(string text, string voiceId);
    }
}
