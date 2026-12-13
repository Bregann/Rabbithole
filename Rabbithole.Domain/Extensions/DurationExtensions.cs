namespace Rabbithole.Domain.Extensions
{
    public static class DurationExtensions
    {
        /// <summary>Seconds as whole minutes, rounded to the nearest (half a minute rounds up), so totals shown together add up as people expect</summary>
        public static int ToRoundedMinutes(this int seconds)
        {
            return (int)Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero);
        }
    }
}
