using Rabbithole.Domain.DTOs.Stations;

namespace Rabbithole.Domain.Interfaces.Helpers.Stations
{
    public interface IStationScheduleHelper
    {
        /// <summary>
        /// Where the host talks in a batch of songs (every two or three songs) and what about. An opening batch starts with
        /// the station's ident
        /// </summary>
        /// <param name="localTime">The listener's time, for the time checks</param>
        StationBreakSlot[] PlanBreaks(StationSongs station, bool opening, DateTime localTime);
    }
}
