using Rabbithole.Domain.Interfaces.Helpers.Stations;

namespace Rabbithole.Domain.Helpers.Stations
{
    /// <summary>
    /// A singleton, so the limit holds across Hangfire's workers and players asking for a clip. Every ElevenLabs plan
    /// allows at least two requests at once (the free plan's limit), and a line takes a second or two to speak
    /// </summary>
    public class StationVoiceGateHelper : IStationVoiceGateHelper
    {
        public const int MaxAtOnce = 2;

        private readonly SemaphoreSlim _gate = new(MaxAtOnce, MaxAtOnce);

        public async Task<T> Run<T>(Func<Task<T>> work)
        {
            await _gate.WaitAsync();

            try
            {
                return await work();
            }
            finally
            {
                _gate.Release();
            }
        }
    }
}
