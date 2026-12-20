using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Stations
{
    public interface IStationSongsService
    {
        /// <summary>The station's name and a random batch of its songs, spread out by artist</summary>
        Task<Result<StationSongs>> GetSongs(StationKind kind, string? id);
    }
}
