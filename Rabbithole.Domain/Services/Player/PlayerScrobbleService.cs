using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Player
{
    /// <summary>Records plays: songs go to Navidrome (which forwards them to ListenBrainz), playlist plays are kept here</summary>
    public class PlayerScrobbleService(AppDbContext context, INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IPlayerScrobbleService
    {
        public async Task<Result> Scrobble(ScrobbleRequest request)
        {
            // Episodes and audiobooks aren't music: their progress is saved instead (PodcastProgressService, AudiobookProgressService)
            if (request.SongId.IsSpokenWordMediaId())
            {
                return Result.Ok();
            }

            var credentials = await currentUserHelper.GetCredentials();

            if (!await navidromeClient.Scrobble(credentials, request.SongId, request.Submission))
            {
                return Result.NotFoundFail("Song not found");
            }

            if (request.Submission)
            {
                Log.Information($"[Player] Scrobbled {request.SongId} for {credentials.Username}");
            }

            return Result.Ok();
        }

        public async Task<Result> RecordPlaylistPlay(RecordPlaylistPlayRequest request)
        {
            var credentials = await currentUserHelper.GetCredentials();

            if (await navidromeClient.GetPlaylist(credentials, request.PlaylistId) == null)
            {
                return Result.NotFoundFail("Playlist not found");
            }

            var userId = currentUserHelper.UserId;
            var now = DateTime.UtcNow;
            var updated = await context.PlaylistPlays
                .Where(x => x.UserId == userId && x.PlaylistId == request.PlaylistId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.PlayedAt, now));

            if (updated == 0)
            {
                context.PlaylistPlays.Add(new PlaylistPlay { UserId = userId, PlaylistId = request.PlaylistId, PlayedAt = now });
                await context.SaveChangesAsync();
            }

            return Result.Ok();
        }
    }
}
