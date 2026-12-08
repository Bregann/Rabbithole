using Rabbithole.Domain.DTOs.Slskd;
using Rabbithole.Domain.Interfaces.Helpers.Slskd;

namespace Rabbithole.Domain.MockSlskd
{
    /// <summary>
    /// DEBUG-only stand-in for slskd, used when the SlskdUrl setting is empty. Like a flaky real one it drops its
    /// Soulseek connection: connected for a minute, then disconnected for 30 seconds, round and round. Reconnecting starts
    /// the minute again, after a couple of seconds of connecting.
    /// </summary>
    public class MockSlskdClient(TimeProvider timeProvider) : ISlskdClient
    {
        public static readonly TimeSpan ConnectingFor = TimeSpan.FromSeconds(2);
        public static readonly TimeSpan ConnectedFor = TimeSpan.FromSeconds(60);
        public static readonly TimeSpan DisconnectedFor = TimeSpan.FromSeconds(30);

        private DateTimeOffset _cycleStart = timeProvider.GetUtcNow() - ConnectingFor;

        public bool IsConfigured => true;

        public Task<SlskdServerState> GetServerState()
        {
            var elapsed = timeProvider.GetUtcNow() - _cycleStart;
            var position = TimeSpan.FromTicks(elapsed.Ticks % (ConnectingFor + ConnectedFor + DisconnectedFor).Ticks);

            var state = position < ConnectingFor
                ? new SlskdServerState { IsConnecting = true, IsTransitioning = true }
                : position < ConnectingFor + ConnectedFor
                    ? new SlskdServerState { Address = "vps.slsknet.org:2271", IsConnected = true, IsLoggedIn = true }
                    : new SlskdServerState();

            return Task.FromResult(state);
        }

        public Task<bool> Connect()
        {
            _cycleStart = timeProvider.GetUtcNow();
            return Task.FromResult(true);
        }
    }
}
