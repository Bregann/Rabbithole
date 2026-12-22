namespace Rabbithole.Tests.Infrastructure
{
    /// <summary>A clock whose waits are over at once, moving the time on by however long they'd have taken</summary>
    public class InstantTimeProvider(DateTimeOffset now) : TestTimeProvider(now)
    {
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Advance(dueTime);
            return System.CreateTimer(callback, state, TimeSpan.Zero, period);
        }
    }
}
