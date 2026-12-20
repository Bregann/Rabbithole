using Rabbithole.Domain.DTOs.ElevenLabs;
using Rabbithole.Domain.DTOs.Stations;

namespace Rabbithole.Domain.Interfaces.Helpers.ElevenLabs
{
    /// <summary>ElevenLabs text to speech. Null when the voice doesn't exist; anything else that goes wrong throws ExternalServiceException</summary>
    public interface IElevenLabsClient
    {
        /// <summary>Throws VoiceQuotaExceededException when the month's characters are used up, VoiceRefusedException when the plan doesn't cover the voice or model</summary>
        Task<HostSpeech?> Speak(string text, string voiceId, string modelId);

        /// <summary>How many characters are used and allowed this month. Null when the key isn't allowed to read it</summary>
        Task<ElevenLabsSubscription?> GetSubscription();
    }
}
