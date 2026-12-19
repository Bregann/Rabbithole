using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Stations;

namespace Rabbithole.Domain.Services.Stations
{
    /// <summary>
    /// Puts the host's clips between a batch's songs. Each subject (a station, an artist, a time of day, a kind of bit) has a
    /// small pool of lines: until it's full a new line is planned and made in the background, after that the pool's lines are
    /// reused, so the writer and the voice are only paid for once per line
    /// </summary>
    public class StationClipService(
        AppDbContext context,
        IStationScheduleHelper scheduleHelper,
        IStationHostSettingsHelper settingsHelper,
        IBackgroundJobClient backgroundJobClient,
        TimeProvider timeProvider) : IStationClipService
    {
        // Before a clip is spoken its length is a guess; the app corrects it once the audio plays
        private const int EstimatedSeconds = 8;

        public async Task<SongItem[]> AddHostBreaks(StationSongs station, bool opening, string? timeZone)
        {
            var songs = station.Songs.Select(x => x.ToSongItem()).ToArray();

            if (!settingsHelper.IsHostOn() || songs.Length == 0)
            {
                return songs;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var slots = scheduleHelper.PlanBreaks(station, opening, TimeZoneInfo.ConvertTimeFromUtc(now, timeZone.ToTimeZone()));
            var voiceId = settingsHelper.GetVoiceId();
            var hostName = settingsHelper.GetHostName();

            HashSet<int> used = [];
            List<int> planned = [];
            var breaks = new List<SongItem>[songs.Length];

            foreach (var slot in slots)
            {
                // Tuning in shouldn't wait for a line to be written, so the opening ident is one that's ready, or else it
                // goes after the first song
                var position = slot.BeforeSongIndex;
                var mustBeReady = position == 0;
                var clip = await PickClip(slot, voiceId, used, mustBeReady, now);

                if (clip == null && mustBeReady && songs.Length > 1)
                {
                    clip = await PickClip(slot, voiceId, used, false, now);
                    position = 1;
                }

                if (clip == null)
                {
                    continue;
                }

                used.Add(clip.Id);

                if (clip.Status == StationClipStatus.Pending)
                {
                    planned.Add(clip.Id);
                }

                (breaks[position] ??= []).Add(ToSongItem(clip, slot, station.Name, hostName));
            }

            foreach (var clipId in planned)
            {
                backgroundJobClient.Enqueue<IStationClipGenerationService>(x => x.GenerateClip(clipId));
            }

            return [.. songs.SelectMany((song, index) => (breaks[index] ?? []).Append(song))];
        }

        /// <summary>
        /// A new clip while the pool isn't full, else one of the pool's clips not already in this batch (a ready one where it
        /// can). Null when there's nothing to use
        /// </summary>
        private async Task<PickedClip?> PickClip(StationBreakSlot slot, string voiceId, HashSet<int> used, bool mustBeReady, DateTime now)
        {
            var pool = await context.StationClips
                .Where(x => x.Segment == slot.Segment && x.Subject == slot.Subject && x.VoiceId == voiceId)
                .Select(x => new PickedClip(x.Id, x.Status, x.DurationSeconds))
                .ToArrayAsync();

            var ready = pool.Where(x => x.Status == StationClipStatus.Ready && !used.Contains(x.Id)).ToArray();

            if (mustBeReady)
            {
                return ready.Length > 0 ? ready[Random.Shared.Next(ready.Length)] : null;
            }

            if (pool.Length < PoolSize(slot.Segment))
            {
                var clip = new StationClip
                {
                    Segment = slot.Segment,
                    Subject = slot.Subject,
                    SubjectName = slot.SubjectName,
                    VoiceId = voiceId,
                    Status = StationClipStatus.Pending,
                    DurationSeconds = EstimatedSeconds,
                    CreatedAt = now,
                    StatusChangedAt = now
                };

                context.StationClips.Add(clip);
                await context.SaveChangesAsync();
                return new PickedClip(clip.Id, clip.Status, clip.DurationSeconds);
            }

            var unused = ready.Length > 0 ? ready : pool.Where(x => !used.Contains(x.Id)).ToArray();
            return unused.Length > 0 ? unused[Random.Shared.Next(unused.Length)] : null;
        }

        /// <summary>How many lines each subject gets before they're reused</summary>
        private static int PoolSize(StationSegment segment) => segment switch
        {
            StationSegment.Ident => 4,
            StationSegment.UpNext => 3,
            StationSegment.JustPlayed => 2,
            _ => 3
        };

        private static SongItem ToSongItem(PickedClip clip, StationBreakSlot slot, string stationName, string hostName) => new()
        {
            Kind = MediaKind.HostClip,
            Id = clip.Id.ToHostClipMediaId(),
            Title = Title(slot),
            ArtistName = hostName,
            AlbumName = stationName,
            DurationSeconds = clip.DurationSeconds,
            IsFavourite = false,
            PlayCount = 0
        };

        private static string Title(StationBreakSlot slot) => slot.Segment switch
        {
            StationSegment.Ident => slot.SubjectName,
            StationSegment.UpNext => $"Coming up: {slot.SubjectName}",
            StationSegment.JustPlayed => $"That was {slot.SubjectName}",
            StationSegment.TimeCheck => "Time check",
            _ => Enum.TryParse<StationBitTheme>(slot.Subject, true, out var theme) ? BitTitle(theme) : "On air"
        };

        private static string BitTitle(StationBitTheme theme) => theme switch
        {
            StationBitTheme.Weather => "The weather",
            StationBitTheme.Advert => "A word from our sponsors",
            StationBitTheme.Dedication => "Dedications",
            StationBitTheme.Traffic => "Travel news",
            StationBitTheme.Competition => "Competition time",
            StationBitTheme.Horoscope => "Your stars",
            _ => "Thought for the day"
        };

        private sealed record PickedClip(int Id, StationClipStatus Status, int DurationSeconds);
    }
}
