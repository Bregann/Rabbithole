using Rabbithole.Domain.DTOs.ElevenLabs;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Interfaces.Helpers.ElevenLabs;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Domain.MockStationHost
{
    /// <summary>
    /// DEBUG-only stand-in for ElevenLabs, used when the ElevenLabsApiKey setting is empty: a short generated tune roughly
    /// as long as the line would take to say. The voice "missing" doesn't exist. Its month never runs out of characters
    /// </summary>
    public class MockElevenLabsClient : IElevenLabsClient
    {
        private const int CharactersPerSecond = 15;

        public Task<HostSpeech?> Speak(string text, string voiceId, string modelId)
        {
            if (voiceId == "missing")
            {
                return Task.FromResult<HostSpeech?>(null);
            }

            var seconds = Math.Clamp(text.Length / CharactersPerSecond, 2, 20);
            return Task.FromResult<HostSpeech?>(new HostSpeech
            {
                Data = MockMedia.SongWav($"host-{text}", seconds),
                ContentType = "audio/wav",
                DurationSeconds = seconds
            });
        }

        public Task<ElevenLabsSubscription?> GetSubscription() => Task.FromResult<ElevenLabsSubscription?>(new ElevenLabsSubscription
        {
            CharacterCount = 0,
            CharacterLimit = 100_000,
            NextCharacterCountResetUnix = DateTimeOffset.UtcNow.AddDays(30).ToUnixTimeSeconds()
        });
    }
}
