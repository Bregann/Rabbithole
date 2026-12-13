using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.DTOs.WrapUp;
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
        public const int PlaylistSongCount = 100;

        /// <summary>How far down the year's ranking to look for songs still in the library, so a few removed songs don't shorten the playlist</summary>
        public const int MaxCandidateCount = 300;

        public async Task<Result<SaveWrapUpPlaylistDto>> SaveTopSongs(SaveWrapUpPlaylistRequest request)
        {
            var zone = request.TimeZone.ToTimeZone();
            var listens = await listenHistoryService.GetListens(request.Year, zone);

            if (listens.Length == 0)
            {
                return Result.NotFoundFail<SaveWrapUpPlaylistDto>($"You haven't listened to anything in {request.Year}");
            }

            var candidates = statsCalculator.Calculate(listens, zone, MaxCandidateCount, 0).TopSongs;
            var songIds = await FindLibrarySongIds(candidates);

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

        /// <summary>
        /// The ids of the first PlaylistSongCount candidates in the library, most played first. Candidates are looked up a
        /// playlist's worth at a time, and only as far as needed
        /// </summary>
        private async Task<string[]> FindLibrarySongIds(WrapUpSongGroup[] candidates)
        {
            var songIds = new List<string>();

            foreach (var batch in candidates.Chunk(PlaylistSongCount))
            {
                var songs = await wrapUpLibraryService.FindSongs(batch);
                songIds.AddRange(songs.OfType<SongItem>().Select(x => x.Id).Where(x => !songIds.Contains(x)));

                if (songIds.Count >= PlaylistSongCount)
                {
                    break;
                }
            }

            return [.. songIds.Take(PlaylistSongCount)];
        }
    }
}
