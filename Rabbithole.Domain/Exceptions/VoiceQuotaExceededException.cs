namespace Rabbithole.Domain.Exceptions
{
    /// <summary>
    /// ElevenLabs turned a line down because the month's characters are used up. Still an upstream failure, but the host's
    /// voice pauses on it rather than trying (and paying for writing) line after line
    /// </summary>
    public class VoiceQuotaExceededException(string message) : ExternalServiceException(message)
    {
    }
}
