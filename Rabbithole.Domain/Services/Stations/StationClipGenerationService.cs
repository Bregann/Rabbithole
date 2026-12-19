using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using Serilog;

namespace Rabbithole.Domain.Services.Stations
{
    /// <summary>
    /// Makes a planned host clip: the writer (Claude or Gemini) writes the line, ElevenLabs speaks it, and the audio is kept.
    /// A clip is claimed first so the background job and a player asking for it don't both pay for it. A clip that can't be
    /// made is deleted, so its pool plans another and the player is given a different clip. Nothing is written or spoken
    /// once the voice's characters for the month run out
    /// </summary>
    public class StationClipGenerationService(
        AppDbContext context,
        IHostLineWriter hostLineWriter,
        IHostPromptBuilder hostPromptBuilder,
        IStationVoiceService voiceService,
        TimeProvider timeProvider) : IStationClipGenerationService
    {
        // A clip still "generating" after this was abandoned (the API restarted mid-way), so it can be claimed again
        private static readonly TimeSpan _abandonedAfter = TimeSpan.FromMinutes(2);

        // Earlier lines from the same pool shown to the writer, so it doesn't repeat itself
        private const int EarlierLineCount = 6;

        public async Task<bool> GenerateClip(int clipId)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var abandoned = now - _abandonedAfter;

            var claimed = await context.StationClips
                .Where(x => x.Id == clipId && (x.Status == StationClipStatus.Pending || (x.Status == StationClipStatus.Generating && x.StatusChangedAt < abandoned)))
                .ExecuteUpdateAsync(x => x.SetProperty(c => c.Status, StationClipStatus.Generating).SetProperty(c => c.StatusChangedAt, now));

            if (claimed == 0)
            {
                return await context.StationClips.AnyAsync(x => x.Id == clipId && x.Status == StationClipStatus.Ready);
            }

            var clip = await context.StationClips
                .Where(x => x.Id == clipId)
                .Select(x => new { x.Segment, x.Subject, x.SubjectName, x.VoiceId, x.Text })
                .FirstAsync();

            // Checked before the line is written, so neither the writer nor the voice is paid for past the month's characters
            if (!await voiceService.CanSpeak())
            {
                await context.StationClips.Where(x => x.Id == clipId).ExecuteDeleteAsync();
                return false;
            }

            try
            {
                var text = clip.Text ?? await WriteLine(clipId, clip.Segment, clip.Subject, clip.SubjectName, clip.VoiceId);

                if (text == null)
                {
                    return await Discard(clipId, "the writer had nothing to say");
                }

                var speech = await voiceService.Speak(text, clip.VoiceId);

                if (speech == null)
                {
                    return await Discard(clipId, $"ElevenLabs doesn't know the voice {clip.VoiceId}");
                }

                context.StationClipAudio.Add(new StationClipAudio { StationClipId = clipId, Data = speech.Data, ContentType = speech.ContentType });
                await context.SaveChangesAsync();

                await context.StationClips
                    .Where(x => x.Id == clipId)
                    .ExecuteUpdateAsync(x => x
                        .SetProperty(c => c.Status, StationClipStatus.Ready)
                        .SetProperty(c => c.DurationSeconds, speech.DurationSeconds)
                        .SetProperty(c => c.StatusChangedAt, timeProvider.GetUtcNow().UtcDateTime));

                Log.Information($"[Stations] Made host clip {clipId} ({clip.Segment} about {clip.SubjectName}, {speech.DurationSeconds}s)");
                return true;
            }
            catch (ExternalServiceException ex)
            {
                return await Discard(clipId, ex.Message);
            }
        }

        /// <summary>Writes the line and keeps it, so if the voice fails the line isn't paid for again</summary>
        private async Task<string?> WriteLine(int clipId, StationSegment segment, string subject, string subjectName, string voiceId)
        {
            var earlier = await context.StationClips
                .Where(x => x.Segment == segment && x.Subject == subject && x.Id != clipId && x.Text != null)
                .OrderByDescending(x => x.Id)
                .Take(EarlierLineCount)
                .Select(x => x.Text!)
                .ToArrayAsync();

            var text = hostPromptBuilder.CleanLine(await hostLineWriter.WriteLine(hostPromptBuilder.Build(segment, subjectName, earlier)));

            if (text != null)
            {
                await context.StationClips.Where(x => x.Id == clipId).ExecuteUpdateAsync(x => x.SetProperty(c => c.Text, text));
            }

            return text;
        }

        private async Task<bool> Discard(int clipId, string reason)
        {
            Log.Warning($"[Stations] Couldn't make host clip {clipId}: {reason}");
            await context.StationClips.Where(x => x.Id == clipId).ExecuteDeleteAsync();
            return false;
        }
    }
}
