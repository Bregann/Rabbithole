using Rabbithole.Domain.DTOs.Stations.Requests;
using Rabbithole.Domain.DTOs.Stations.Responses;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Stations
{
    /// <summary>
    /// Stations: endless shuffles of the library (Rabbithole Radio), a playlist, a genre or a decade, with a goofy host
    /// talking between the songs. Each call is one batch; the app asks for the next as the queue runs low
    /// </summary>
    public class StationsService(IStationSongsService stationSongsService, IStationClipService stationClipService, IStationHostSettingsHelper settingsHelper) : IStationsService
    {
        public async Task<Result<GetStationDto>> GetStation(GetStationRequest request)
        {
            var songs = await stationSongsService.GetSongs(request.Kind, request.Id);

            if (!songs.Success)
            {
                return songs.ErrorType == ResultErrorType.NotFound
                    ? Result.NotFoundFail<GetStationDto>(songs.Error)
                    : Result.Fail<GetStationDto>(songs.Error);
            }

            var items = await stationClipService.AddHostBreaks(songs.Value, request.Opening, request.TimeZone);
            Log.Information($"[Stations] {songs.Value.Name}: {songs.Value.Songs.Length} songs, {items.Length - songs.Value.Songs.Length} host clips");

            return Result.Ok(new GetStationDto
            {
                Name = songs.Value.Name,
                HostName = settingsHelper.IsHostOn() ? settingsHelper.GetHostName() : null,
                Items = items
            });
        }
    }
}
