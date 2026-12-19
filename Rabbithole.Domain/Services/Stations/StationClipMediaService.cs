using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Http;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Results;
using System.Globalization;

namespace Rabbithole.Domain.Services.Stations
{
    /// <summary>
    /// Plays a host clip. One that isn't made yet is made now (the player asks a song or two early, so there's time); one
    /// being made elsewhere is waited for. When a clip can't be had, another ready clip in the same voice plays instead, so
    /// the station never stops for a line that didn't work out
    /// </summary>
    public class StationClipMediaService(AppDbContext context, IStationClipGenerationService generationService, TimeProvider timeProvider) : IStationClipMediaService
    {
        private static readonly TimeSpan _waitStep = TimeSpan.FromMilliseconds(500);
        private const int MaxWaitSteps = 40;

        public async Task<Result<StreamResult>> StreamClip(int clipId, string? range)
        {
            var clip = await context.StationClips
                .Where(x => x.Id == clipId)
                .Select(x => new { x.Status, x.VoiceId })
                .FirstOrDefaultAsync();

            if (clip == null)
            {
                return Result.NotFoundFail<StreamResult>("The host has lost their voice");
            }

            if (clip.Status != StationClipStatus.Ready && !await generationService.GenerateClip(clipId) && !await WaitUntilReady(clipId))
            {
                var standIn = await context.StationClips
                    .Where(x => x.VoiceId == clip.VoiceId && x.Status == StationClipStatus.Ready)
                    .OrderBy(_ => EF.Functions.Random())
                    .Select(x => (int?)x.Id)
                    .FirstOrDefaultAsync();

                if (standIn == null)
                {
                    return Result.NotFoundFail<StreamResult>("The host has lost their voice");
                }

                clipId = standIn.Value;
            }

            var audio = await context.StationClipAudio
                .Where(x => x.StationClipId == clipId)
                .Select(x => new { x.Data, x.ContentType })
                .FirstOrDefaultAsync();

            if (audio == null)
            {
                return Result.NotFoundFail<StreamResult>("The host has lost their voice");
            }

            return Result.Ok(Slice(audio.Data, audio.ContentType, range));
        }

        /// <summary>Waits for a clip someone else is making. False when it's gone (it couldn't be made) or takes too long</summary>
        private async Task<bool> WaitUntilReady(int clipId)
        {
            for (var step = 0; step < MaxWaitSteps; step++)
            {
                var status = await context.StationClips.Where(x => x.Id == clipId).Select(x => (StationClipStatus?)x.Status).FirstOrDefaultAsync();

                if (status is null or StationClipStatus.Pending)
                {
                    return false;
                }

                if (status == StationClipStatus.Ready)
                {
                    return true;
                }

                await Task.Delay(_waitStep, timeProvider);
            }

            return false;
        }

        /// <summary>The whole clip, or the range asked for, like a song from Navidrome</summary>
        private static StreamResult Slice(byte[] data, string contentType, string? range)
        {
            var requested = LocalFileStreamer.ParseRange(range, data.Length);

            if (requested == null)
            {
                return new StreamResult { Content = new MemoryStream(data, false), ContentType = contentType, ContentLength = data.Length, AcceptsRanges = true };
            }

            var (start, end) = requested.Value;
            var length = (int)(end - start + 1);

            return new StreamResult
            {
                Content = new MemoryStream(data, (int)start, length, false),
                ContentType = contentType,
                ContentLength = length,
                ContentRange = $"bytes {start.ToString(CultureInfo.InvariantCulture)}-{end.ToString(CultureInfo.InvariantCulture)}/{data.Length.ToString(CultureInfo.InvariantCulture)}",
                IsPartial = true,
                AcceptsRanges = true
            };
        }
    }
}
