using Rabbithole.Domain.Interfaces.Helpers.Loudness;

namespace Rabbithole.Domain.Helpers.Loudness
{
    /// <summary>A singleton, so it holds across Hangfire's workers and everyone's requests</summary>
    public class LoudnessQueueHelper(TimeProvider timeProvider) : ILoudnessQueueHelper
    {
        public const int MaxAtOnce = 2;

        /// <summary>A claim that's never released (its job was lost) runs out after this</summary>
        public static readonly TimeSpan ClaimLength = TimeSpan.FromMinutes(10);

        private readonly Dictionary<string, DateTimeOffset> _claims = [];
        private readonly SemaphoreSlim _gate = new(MaxAtOnce, MaxAtOnce);
        private readonly Lock _lock = new();

        public string[] Claim(string[] songIds)
        {
            var now = timeProvider.GetUtcNow();

            lock (_lock)
            {
                foreach (var expired in _claims.Where(x => x.Value <= now).Select(x => x.Key).ToArray())
                {
                    _claims.Remove(expired);
                }

                return [.. songIds.Where(x => _claims.TryAdd(x, now + ClaimLength))];
            }
        }

        public void Release(string songId)
        {
            lock (_lock)
            {
                _claims.Remove(songId);
            }
        }

        public async Task Run(Func<Task> work)
        {
            await _gate.WaitAsync();

            try
            {
                await work();
            }
            finally
            {
                _gate.Release();
            }
        }
    }
}
