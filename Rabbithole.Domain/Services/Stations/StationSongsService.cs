using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using System.Globalization;

namespace Rabbithole.Domain.Services.Stations
{
    /// <summary>
    /// Picks a batch of a station's songs at random. The library, genre and decade stations leave out what the user marked
    /// "Not for me" (and live recordings when radio leaves them out); a playlist plays everything in it, as the user chose it
    /// </summary>
    public class StationSongsService(
        AppDbContext context,
        INavidromeClient navidromeClient,
        IBlocklistService blocklistService,
        ICurrentUserHelper currentUserHelper) : IStationSongsService
    {
        public const string LibraryStationName = "Rabbithole Radio";

        private const int BatchSize = 25;

        // Asked for on top of the batch, as some are left out
        private const int Spare = 10;

        public async Task<Result<StationSongs>> GetSongs(StationKind kind, string? id)
        {
            var credentials = await currentUserHelper.GetCredentials();

            return kind switch
            {
                StationKind.Library => await Filtered(LibraryStationName, "library", await navidromeClient.GetRandomSongs(credentials, BatchSize + Spare), "Your library is empty"),
                StationKind.Genre => await GenreSongs(credentials, id),
                StationKind.Decade => await DecadeSongs(credentials, id),
                StationKind.Playlist => await PlaylistSongs(credentials, id),
                _ => Result.Fail<StationSongs>("Choose a station")
            };
        }

        private async Task<Result<StationSongs>> GenreSongs(NavidromeCredentials credentials, string? genre)
        {
            if (string.IsNullOrWhiteSpace(genre))
            {
                return Result.Fail<StationSongs>("Choose a genre");
            }

            var songs = await navidromeClient.GetRandomSongs(credentials, BatchSize + Spare, genre, null, null);
            return await Filtered($"{genre} Radio", $"genre:{genre.ToLowerInvariant()}", songs, "There are no songs in this genre");
        }

        private async Task<Result<StationSongs>> DecadeSongs(NavidromeCredentials credentials, string? id)
        {
            if (!int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var decade) || decade % 10 != 0 || decade < 1900 || decade > 2100)
            {
                return Result.Fail<StationSongs>("Choose a decade");
            }

            var songs = await navidromeClient.GetRandomSongs(credentials, BatchSize + Spare, null, decade, decade + 9);
            return await Filtered($"{DecadeName(decade)} Radio", $"decade:{decade}", songs, $"There's nothing from the {DecadeName(decade)} in your library");
        }

        private async Task<Result<StationSongs>> PlaylistSongs(NavidromeCredentials credentials, string? playlistId)
        {
            var playlist = string.IsNullOrWhiteSpace(playlistId) ? null : await navidromeClient.GetPlaylist(credentials, playlistId);

            if (playlist == null)
            {
                return Result.NotFoundFail<StationSongs>("Playlist not found");
            }

            if (playlist.Entry.Length == 0)
            {
                return Result.NotFoundFail<StationSongs>("This playlist is empty");
            }

            return Result.Ok(new StationSongs
            {
                Name = $"{playlist.Name} Radio",
                Key = $"playlist:{playlist.Id}",
                Songs = playlist.Entry.DistinctBy(x => x.Id).OrderBy(_ => Random.Shared.Next()).Take(BatchSize).ToArray().SpreadOutArtists()
            });
        }

        /// <summary>1990 is the 90s, 2000 the 2000s</summary>
        public static string DecadeName(int decade) => decade >= 2000 ? $"{decade}s" : $"{decade % 100:00}s";

        private async Task<Result<StationSongs>> Filtered(string name, string key, NavidromeSong[] songs, string emptyError)
        {
            var blocklist = await blocklistService.GetBlocklist();
            var userId = currentUserHelper.UserId;
            var skipLive = await context.Users.Where(x => x.Id == userId).Select(x => x.RadioSkipsLiveSongs).FirstOrDefaultAsync();

            var kept = songs
                .DistinctBy(x => x.Id)
                .Where(x => !blocklist.IsBlocked(x) && !(skipLive && x.IsLiveRecording()))
                .Take(BatchSize)
                .ToArray();

            if (kept.Length == 0)
            {
                return Result.NotFoundFail<StationSongs>(emptyError);
            }

            return Result.Ok(new StationSongs { Name = name, Key = key, Songs = kept.SpreadOutArtists() });
        }
    }
}
