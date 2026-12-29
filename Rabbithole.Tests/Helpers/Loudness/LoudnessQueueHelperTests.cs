using Rabbithole.Domain.Helpers.Loudness;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Helpers.Loudness
{
    [TestFixture]
    public class LoudnessQueueHelperTests
    {
        private TestTimeProvider _timeProvider = null!;
        private LoudnessQueueHelper _queue = null!;

        [SetUp]
        public void SetUp()
        {
            _timeProvider = new TestTimeProvider(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
            _queue = new LoudnessQueueHelper(_timeProvider);
        }

        [Test]
        public void Claim_ASongAlreadyWaiting_ShouldLeaveItOut()
        {
            // Arrange
            _queue.Claim(["s-1"]);

            // Act & Assert
            Assert.That(_queue.Claim(["s-1", "s-2"]), Is.EqualTo(new[] { "s-2" }));
        }

        [Test]
        public void Claim_AfterRelease_ShouldClaimItAgain()
        {
            // Arrange
            _queue.Claim(["s-1"]);
            _queue.Release("s-1");

            // Act & Assert
            Assert.That(_queue.Claim(["s-1"]), Is.EqualTo(new[] { "s-1" }));
        }

        [Test]
        public void Claim_OneNeverReleased_ShouldRunOut()
        {
            // Arrange
            _queue.Claim(["s-1"]);
            _timeProvider.Advance(LoudnessQueueHelper.ClaimLength);

            // Act & Assert
            Assert.That(_queue.Claim(["s-1"]), Is.EqualTo(new[] { "s-1" }));
        }

        [Test]
        public async Task Run_WithMoreThanTheLimit_ShouldMakeTheRestWait()
        {
            // Arrange
            var finish = new TaskCompletionSource();
            var started = 0;
            Task Work()
            {
                Interlocked.Increment(ref started);
                return finish.Task;
            }

            // Act
            var runs = Enumerable.Range(0, LoudnessQueueHelper.MaxAtOnce + 1).Select(_ => _queue.Run(Work)).ToArray();
            var startedAtFirst = started;
            finish.SetResult();
            await Task.WhenAll(runs);

            // Assert
            Assert.That(startedAtFirst, Is.EqualTo(LoudnessQueueHelper.MaxAtOnce));
            Assert.That(started, Is.EqualTo(LoudnessQueueHelper.MaxAtOnce + 1));
        }
    }
}
