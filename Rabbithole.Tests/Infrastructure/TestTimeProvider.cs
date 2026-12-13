namespace Rabbithole.Tests.Infrastructure
{
    /// <summary>A clock a test can set and move on, for weekly limits and the mocks' timelines</summary>
    public class TestTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;

        public void Advance(TimeSpan by) => Now += by;
    }
}
