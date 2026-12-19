using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.DTOs.Stations;

namespace Rabbithole.Domain.Interfaces.Api.Stations
{
    public interface IStationClipService
    {
        /// <summary>
        /// The batch's songs with the host's clips between them: clips already made where there are enough, new ones (made in
        /// the background) where there aren't. Just the songs when the host is off
        /// </summary>
        Task<SongItem[]> AddHostBreaks(StationSongs station, bool opening, string? timeZone);
    }
}
