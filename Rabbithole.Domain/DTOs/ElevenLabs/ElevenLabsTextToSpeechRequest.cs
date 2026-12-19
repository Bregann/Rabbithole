using System.Text.Json.Serialization;

namespace Rabbithole.Domain.DTOs.ElevenLabs
{
    /// <summary>ElevenLabs' text-to-speech request body</summary>
    public class ElevenLabsTextToSpeechRequest
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = "";

        [JsonPropertyName("model_id")]
        public string ModelId { get; set; } = "";
    }
}
