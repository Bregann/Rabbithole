namespace Rabbithole.Domain.Interfaces.Helpers.Stations
{
    /// <summary>
    /// Lets only a couple of lines be spoken at once. Tuning in plans several clips together, and ElevenLabs turns away
    /// requests past the plan's concurrency limit (HTTP 429), so the rest wait their turn instead
    /// </summary>
    public interface IStationVoiceGateHelper
    {
        Task<T> Run<T>(Func<Task<T>> work);
    }
}
