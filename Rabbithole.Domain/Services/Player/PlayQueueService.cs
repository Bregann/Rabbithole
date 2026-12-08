using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.DTOs.Player.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Player
{
    /// <summary>
    /// The queue lives in Navidrome (savePlayQueue), so it follows the user across devices and other clients. Navidrome only
    /// knows songs, so podcast episodes are left out of the saved queue; their own progress is saved separately
    /// </summary>
    public class PlayQueueService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IPlayQueueService
    {
        private const int MaxQueueLength = 1000;

        public async Task<GetPlayQueueDto> GetPlayQueue()
        {
            var credentials = await currentUserHelper.GetCredentials();
            var queue = await navidromeClient.GetPlayQueue(credentials);

            if (queue == null)
            {
                return new GetPlayQueueDto { PositionMs = 0 };
            }

            return new GetPlayQueueDto
            {
                Songs = [.. queue.Entry.Select(x => x.ToSongItem())],
                CurrentSongId = queue.Current,
                PositionMs = queue.Position ?? 0
            };
        }

        public async Task<Result> SavePlayQueue(SavePlayQueueRequest request)
        {
            if (request.SongIds.Length > MaxQueueLength)
            {
                return Result.Fail($"The queue can hold up to {MaxQueueLength} songs");
            }

            if (request.CurrentSongId != null && !request.SongIds.Contains(request.CurrentSongId))
            {
                return Result.Fail("The current song isn't in the queue");
            }

            var songIds = request.SongIds.Where(x => !x.IsSpokenWordMediaId()).ToArray();
            var onEpisode = request.CurrentSongId?.IsSpokenWordMediaId() ?? false;

            var credentials = await currentUserHelper.GetCredentials();
            await navidromeClient.SavePlayQueue(credentials, songIds, onEpisode ? null : request.CurrentSongId, onEpisode ? 0 : Math.Max(0, request.PositionMs));
            return Result.Ok();
        }
    }
}
