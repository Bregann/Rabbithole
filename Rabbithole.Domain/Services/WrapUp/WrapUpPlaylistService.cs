using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.DTOs.WrapUp.Requests;
using Rabbithole.Domain.DTOs.WrapUp.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.WrapUp;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.WrapUp
{
    public class WrapUpPlaylistService(IListenHistoryService listenHistoryService, IWrapUpStatsCalculator statsCalculator, IWrapUpLibraryService wrapUpLibraryService, INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IWrapUpPlaylistService
    {
        public const int PlaylistSongCount = 50;

        public async Task<Result<SaveWrapUpPlaylistDto>> SaveTopSongs(SaveWrapUpPlaylistRequest request)
        {
            var zone = request.TimeZone.ToTimeZone();
            var listens = await listenHistoryService.GetListens(request.Year, zone);

            if (listens.Length == 0)
            {
                return Result.NotFoundFail<SaveWrapUpPlaylistDto>($"You haven't listened to anything in {request.Year}");
            }

            var stats = statsCalculator.Calculate(listens, zone, PlaylistSongCount, 0);
            var songs = await wrapUpLibraryService.FindSongs(stats.TopSongs);
            string[] songIds = [.. songs.OfType<SongItem>().Select(x => x.Id).Distinct()];

            if (songIds.Length == 0)
            {
                return Result.Fail<SaveWrapUpPlaylistDto>($"None of your top songs from {request.Year} are in your library");
            }

            var credentials = await currentUserHelper.GetCredentials();
            var name = $"Your top songs {request.Year}";

            // Saving again replaces the songs in the playlist made last time, rather than making another
            var existing = (await navidromeClient.GetPlaylists(credentials))
                .FirstOrDefault(x => x.Name == name && string.Equals(x.Owner, credentials.Username, StringComparison.OrdinalIgnoreCase));

            if (existing != null && await navidromeClient.ReplacePlaylistSongs(credentials, existing.Id, songIds))
            {
                Log.Information($"[WrapUp] Updated {name} for {credentials.Username} with {songIds.Length} songs");
                return Result.Ok(new SaveWrapUpPlaylistDto { PlaylistId = existing.Id, Name = name, SongCount = songIds.Length });
            }

            var created = await navidromeClient.CreatePlaylist(credentials, name, songIds)
                ?? throw new InvalidOperationException($"Navidrome didn't return the new playlist {name}");

            Log.Information($"[WrapUp] Saved {name} for {credentials.Username} with {songIds.Length} songs");
            return Result.Ok(new SaveWrapUpPlaylistDto { PlaylistId = created.Id, Name = name, SongCount = songIds.Length });
        }
    }
}
