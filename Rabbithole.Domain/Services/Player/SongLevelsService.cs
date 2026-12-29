using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.DTOs.Player.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Loudness;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Player
{
    /// <summary>
    /// Tells players how loud songs are so they can level the volume. Players do the levelling themselves, so the audio (and
    /// every cached or downloaded copy of it) stays as it is whatever level someone picks
    /// </summary>
    public class SongLevelsService(AppDbContext context, IUserContextHelper userContextHelper, ILoudnessQueueHelper loudnessQueueHelper,
        IBackgroundJobClient backgroundJobClient) : ISongLevelsService
    {
        public const int MaxSongs = 100;

        public async Task<Result<GetSongLevelsDto>> GetSongLevels(GetSongLevelsRequest request)
        {
            if (request.SongIds.Length > MaxSongs)
            {
                return Result.Fail<GetSongLevelsDto>($"Ask for up to {MaxSongs} songs at a time");
            }

            var songIds = request.SongIds.Where(x => !string.IsNullOrWhiteSpace(x) && !x.IsOwnMediaId()).Distinct().ToArray();
            var levels = await context.SongLoudness
                .Where(x => songIds.Contains(x.SongId))
                .Select(x => new SongLevelItem { SongId = x.SongId, LoudnessLufs = x.LoudnessLufs })
                .ToArrayAsync();

            if (request.MeasureMissing)
            {
                var missing = loudnessQueueHelper.Claim([.. songIds.Except(levels.Select(x => x.SongId))]);

                if (missing.Length > 0)
                {
                    var userId = userContextHelper.GetUserId();
                    backgroundJobClient.Enqueue<ISongLoudnessService>(service => service.MeasureSongs(userId, missing));
                }
            }

            return Result.Ok(new GetSongLevelsDto { Levels = levels });
        }
    }
}
