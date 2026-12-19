namespace Rabbithole.Domain.DTOs.Stations
{
    /// <summary>What a line writer (Claude or Gemini) is asked. Internal only</summary>
    public class HostLinePrompt
    {
        public required string SystemPrompt { get; init; }
        public required string UserPrompt { get; init; }
    }
}
