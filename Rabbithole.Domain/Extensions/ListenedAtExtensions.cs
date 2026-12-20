namespace Rabbithole.Domain.Extensions
{
    /// <summary>When a place in an episode or audiobook was reached, as the app reports it for a place it kept offline</summary>
    public static class ListenedAtExtensions
    {
        /// <summary>
        /// The time to save a place as: when the app says it was reached, as UTC, or now when it doesn't say. A device's
        /// clock can run ahead, so never later than now: a place from the future would win over every later save
        /// </summary>
        public static DateTime ToListenedAt(this DateTime? listenedAt, DateTime utcNow)
        {
            if (listenedAt == null)
            {
                return utcNow;
            }

            var utc = listenedAt.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(listenedAt.Value, DateTimeKind.Utc)
                : listenedAt.Value.ToUniversalTime();

            return utc < utcNow ? utc : utcNow;
        }
    }
}
