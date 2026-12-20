using Rabbithole.Domain.Helpers.Stations;

namespace Rabbithole.Tests.Helpers.Stations
{
    [TestFixture]
    public class StationVoiceGateHelperTests
    {
        [Test]
        public async Task Run_WithManyLinesAtOnce_ShouldOnlyRunTwoTogether()
        {
            // Arrange
            var gate = new StationVoiceGateHelper();
            var release = new TaskCompletionSource();
            var running = 0;
            var mostRunning = 0;

            async Task<int> Work()
            {
                var now = Interlocked.Increment(ref running);
                InterlockedMax(ref mostRunning, now);
                await release.Task;
                Interlocked.Decrement(ref running);
                return now;
            }

            // Act
            var lines = Enumerable.Range(0, 6).Select(_ => gate.Run(Work)).ToArray();
            await Task.Delay(100);
            var startedBeforeRelease = Volatile.Read(ref running);
            release.SetResult();
            await Task.WhenAll(lines);

            // Assert
            Assert.That(startedBeforeRelease, Is.EqualTo(StationVoiceGateHelper.MaxAtOnce));
            Assert.That(mostRunning, Is.EqualTo(StationVoiceGateHelper.MaxAtOnce));
        }

        [Test]
        public async Task Run_WhenALineFails_ShouldLetTheNextOneThrough()
        {
            // Arrange
            var gate = new StationVoiceGateHelper();

            for (var i = 0; i < StationVoiceGateHelper.MaxAtOnce; i++)
            {
                await Assert.ThrowsAsync<InvalidOperationException>(() => gate.Run<int>(() => throw new InvalidOperationException()));
            }

            // Act
            var result = await gate.Run(() => Task.FromResult(42)).WaitAsync(TimeSpan.FromSeconds(5));

            // Assert
            Assert.That(result, Is.EqualTo(42));
        }

        private static void InterlockedMax(ref int target, int value)
        {
            int current;

            while (value > (current = Volatile.Read(ref target)) && Interlocked.CompareExchange(ref target, value, current) != current)
            {
            }
        }
    }
}
