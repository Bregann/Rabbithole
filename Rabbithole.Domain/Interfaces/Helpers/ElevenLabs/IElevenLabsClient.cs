using Rabbithole.Domain.DTOs.Stations;

namespace Rabbithole.Domain.Interfaces.Helpers.ElevenLabs
{
    /// <summary>ElevenLabs text to speech. Null when the voice doesn't exist; anything else that goes wrong throws ExternalServiceException</summary>
    public interface IElevenLabsClient
    {
        Task<HostSpeech?> Speak(string text, string voiceId, string modelId);
    }
}
