namespace Rabbithole.Domain.DTOs.Gemini
{
    // Gemini's generateContent request and response (https://ai.google.dev/api/generate-content), only the parts used

    public class GeminiGenerateContentRequest
    {
        public GeminiContent? SystemInstruction { get; set; }
        public GeminiContent[] Contents { get; set; } = [];
        public GeminiGenerationConfig? GenerationConfig { get; set; }
    }

    public class GeminiContent
    {
        public string? Role { get; set; }
        public GeminiPart[] Parts { get; set; } = [];
    }

    public class GeminiPart
    {
        public string? Text { get; set; }

        /// <summary>True for a thinking model's own reasoning, which isn't part of the answer</summary>
        public bool? Thought { get; set; }
    }

    public class GeminiGenerationConfig
    {
        public double? Temperature { get; set; }
        public int? MaxOutputTokens { get; set; }
    }

    public class GeminiGenerateContentResponse
    {
        public GeminiCandidate[] Candidates { get; set; } = [];
        public GeminiPromptFeedback? PromptFeedback { get; set; }
    }

    public class GeminiCandidate
    {
        public GeminiContent? Content { get; set; }
        public string? FinishReason { get; set; }
    }

    public class GeminiPromptFeedback
    {
        public string? BlockReason { get; set; }
    }
}
