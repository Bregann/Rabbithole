namespace Rabbithole.Domain.Extensions
{
    /// <summary>The wrap-up counts days, hours and years in the listener's own time zone, which the app sends as an IANA id</summary>
    public static class TimeZoneExtensions
    {
        /// <summary>The time zone with this IANA id ("Europe/London"); UTC when it's missing or unknown</summary>
        public static TimeZoneInfo ToTimeZone(this string? timeZoneId)
        {
            if (string.IsNullOrWhiteSpace(timeZoneId))
            {
                return TimeZoneInfo.Utc;
            }

            return TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId.Trim(), out var zone) ? zone : TimeZoneInfo.Utc;
        }

        /// <summary>Midnight on 1 January of the year in the time zone, as UTC</summary>
        public static DateTime StartOfYearUtc(this TimeZoneInfo zone, int year)
        {
            var midnight = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

            // A few zones have moved their clocks at midnight on 1 January; the first real minute of the year is an hour on
            while (zone.IsInvalidTime(midnight))
            {
                midnight = midnight.AddHours(1);
            }

            return TimeZoneInfo.ConvertTimeToUtc(midnight, zone);
        }

        /// <summary>The year it is now in the time zone</summary>
        public static int CurrentYear(this TimeZoneInfo zone, DateTime utcNow)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), zone).Year;
        }
    }
}
