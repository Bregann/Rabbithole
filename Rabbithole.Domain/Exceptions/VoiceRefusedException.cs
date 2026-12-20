namespace Rabbithole.Domain.Exceptions
{
    /// <summary>
    /// ElevenLabs won't speak for this account (HTTP 402), whatever characters are left: most often a Voice Library voice,
    /// which needs a paid plan through the API, or a model the plan doesn't include. The voice rests rather than retrying
    /// (and paying for writing) line after line
    /// </summary>
    public class VoiceRefusedException(string message) : ExternalServiceException(message)
    {
    }
}
