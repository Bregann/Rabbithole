using Rabbithole.Domain.DTOs.WrapUp;

namespace Rabbithole.Domain.Interfaces.Helpers.WrapUp
{
    /// <summary>Works out a year's wrap-up from its listens</summary>
    public interface IWrapUpStatsCalculator
    {
        /// <summary>
        /// The totals, top songs, albums and artists, and when the listening happened, in the given time zone. The listens
        /// must already be limited to the year
        /// </summary>
        WrapUpStats Calculate(IReadOnlyList<ListenRecord> listens, TimeZoneInfo zone, int topSongCount, int topCount);
    }
}
