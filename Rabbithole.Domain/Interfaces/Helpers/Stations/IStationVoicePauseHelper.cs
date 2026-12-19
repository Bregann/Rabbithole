namespace Rabbithole.Domain.Interfaces.Helpers.Stations
{
    /// <summary>
    /// Whether the host's voice is resting, because ElevenLabs' characters ran out (or can't be checked). While it rests no
    /// new clips are planned or made, so nothing more is spent on writing or speaking; the clips already made keep playing
    /// </summary>
    public interface IStationVoicePauseHelper
    {
        bool IsPaused(DateTime utcNow);

        void PauseUntil(DateTime utcUntil, string reason);
    }
}
