using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.ElevenLabs
{
    /// <summary>The parts of ElevenLabs' subscription (GET /v1/user/subscription) that say how many characters are left this month</summary>
    public class ElevenLabsSubscription
    {
        [JsonPropertyName("character_count")]
        public long CharacterCount { get; set; }

        [JsonPropertyName("character_limit")]
        public long? CharacterLimit { get; set; }

        [JsonPropertyName("next_character_count_reset_unix")]
        public long? NextCharacterCountResetUnix { get; set; }
    }
}
