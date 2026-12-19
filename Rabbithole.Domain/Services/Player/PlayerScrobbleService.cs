using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Player
{
    /// <summary>
    /// Records plays: songs go to Navidrome (which forwards them to ListenBrainz) and into the listen history for the
    /// yearly wrap-up
    /// </summary>
    public class PlayerScrobbleService(AppDbContext context, INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IPlayerScrobbleService
    {
        public async Task<Result> Scrobble(ScrobbleRequest request)
        {
            // Episodes and audiobooks aren't music: their progress is saved instead (PodcastProgressService, AudiobookProgressService).
            // A station host's clips aren't anything to remember
            if (request.SongId.IsOwnMediaId())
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
                await RecordListen(credentials, request.SongId);
                Log.Information($"[Player] Scrobbled {request.SongId} for {credentials.Username}");
            }

            return Result.Ok();
        }

        /// <summary>Copies the song's details in, so the history still reads right if the library changes later</summary>
        private async Task RecordListen(NavidromeCredentials credentials, string songId)
        {
            var song = await navidromeClient.GetSong(credentials, songId);

            if (song == null)
            {
                Log.Warning($"[Player] Couldn't add {songId} to {credentials.Username}'s listens: Navidrome no longer has it");
                return;
            }

            context.Listens.Add(new Listen
            {
                UserId = currentUserHelper.UserId,
                ListenedAt = DateTime.UtcNow,
                Source = ListenSource.Rabbithole,
                Title = song.Title.Truncate(512),
                ArtistName = (song.Artist ?? "Unknown artist").Truncate(512),
                AlbumName = song.Album?.Truncate(512),
                DurationSeconds = song.Duration > 0 ? song.Duration : null,
                SongId = song.Id,
                AlbumId = song.AlbumId,
                ArtistId = song.ArtistId,
                RecordingMbid = song.MusicBrainzId?.Truncate(36)
            });

            await context.SaveChangesAsync();
        }
    }
}
