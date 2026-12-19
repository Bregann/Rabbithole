using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Serilog;

namespace Rabbithole.Domain.Helpers.Stations
{
    /// <summary>
    /// Kept in memory: after a restart the first clip checks the allowance again, which only costs a quick look at
    /// ElevenLabs' subscription
    /// </summary>
    public class StationVoicePauseHelper : IStationVoicePauseHelper
    {
        private long _pausedUntilTicks;

        public bool IsPaused(DateTime utcNow) => utcNow.Ticks < Interlocked.Read(ref _pausedUntilTicks);

        public void PauseUntil(DateTime utcUntil, string reason)
        {
            var previous = Interlocked.Exchange(ref _pausedUntilTicks, utcUntil.Ticks);

            if (previous != utcUntil.Ticks)
            {
                Log.Warning($"[Stations] The host's voice is resting until {utcUntil:yyyy-MM-dd HH:mm} UTC: {reason}. Clips already made still play");
            }
        }
    }
}
