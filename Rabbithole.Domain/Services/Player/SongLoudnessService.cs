using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Loudness;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Serilog;

namespace Rabbithole.Domain.Services.Player
{
    /// <summary>
    /// Finds out how loud each song is once and keeps it: from its ReplayGain tag, else by measuring the original file. Songs
    /// about to play go first; the hourly job works through the rest of the library
    /// </summary>
    public class SongLoudnessService(AppDbContext context, INavidromeClient navidromeClient, IUserCredentialsHelper userCredentialsHelper,
        ILoudnessMeter loudnessMeter, ILoudnessQueueHelper loudnessQueueHelper, TimeProvider timeProvider) : ISongLoudnessService
    {
        public const int PageSize = 500;

        /// <summary>Failures one after another before a run gives up: Navidrome is down, or ffmpeg isn't there</summary>
        public const int MaxFailuresInARow = 5;

        /// <summary>Less than the hour between runs, so they never overlap and the server gets a rest</summary>
        public static readonly TimeSpan LibraryRunLength = TimeSpan.FromMinutes(30);

        /// <summary>Not retried: the player asks again while the song is still unknown</summary>
        [AutomaticRetry(Attempts = 0)]
        public async Task MeasureSongs(int userId, string[] songIds)
        {
            try
            {
                var credentials = await userCredentialsHelper.GetCredentials(userId);

                if (credentials == null)
                {
                    return;
                }

                foreach (var songId in songIds)
                {
                    await loudnessQueueHelper.Run(async () =>
                    {
                        var song = await navidromeClient.GetSong(credentials, songId);

                        if (song != null && !await context.SongLoudness.AnyAsync(x => x.SongId == songId))
                        {
                            await TryCheck(credentials, song);
                        }
                    });
                }
            }
            finally
            {
                foreach (var songId in songIds)
                {
                    loudnessQueueHelper.Release(songId);
                }
            }
        }

        [AutomaticRetry(Attempts = 0)]
        public async Task MeasureLibrary()
        {
            var endsAt = timeProvider.GetUtcNow() + LibraryRunLength;
            var userIds = await context.Users.OrderBy(x => x.Id).Select(x => x.Id).ToArrayAsync();
            var tried = new HashSet<string>();
            var checkedCount = 0;
            var failures = 0;

            foreach (var userId in userIds)
            {
                var credentials = await userCredentialsHelper.GetCredentials(userId);

                // Someone whose Navidrome password has changed since they signed in shouldn't stop everyone else's songs
                if (credentials == null || !await navidromeClient.Ping(credentials))
                {
                    continue;
                }

                for (var offset = 0; ; offset += PageSize)
                {
                    var songs = await navidromeClient.GetSongs(credentials, PageSize, offset);

                    foreach (var song in await WithoutLoudness(songs))
                    {
                        if (timeProvider.GetUtcNow() >= endsAt)
                        {
                            Log.Information($"[Loudness] Checked {checkedCount} songs, carrying on next time");
                            return;
                        }

                        if (!tried.Add(song.Id))
                        {
                            continue;
                        }

                        if (await TryCheck(credentials, song))
                        {
                            checkedCount++;
                            failures = 0;
                        }
                        else if (++failures >= MaxFailuresInARow)
                        {
                            Log.Warning($"[Loudness] Stopped after {failures} failures in a row, having checked {checkedCount} songs");
                            return;
                        }
                    }

                    if (songs.Length < PageSize)
                    {
                        break;
                    }
                }
            }

            if (checkedCount > 0)
            {
                Log.Information($"[Loudness] Checked {checkedCount} songs. That's the whole library done");
            }
        }

        /// <summary>The songs never checked, and those whose file has been replaced since</summary>
        private async Task<NavidromeSong[]> WithoutLoudness(NavidromeSong[] songs)
        {
            var ids = songs.Select(x => x.Id).ToArray();
            var known = await context.SongLoudness
                .Where(x => ids.Contains(x.SongId))
                .Select(x => new { x.SongId, x.FileSizeBytes })
                .ToDictionaryAsync(x => x.SongId, x => x.FileSizeBytes);

            return [.. songs.Where(x => !known.TryGetValue(x.Id, out var size) || size != x.Size)];
        }

        /// <summary>False when it couldn't be checked this time. One bad song never stops the rest</summary>
        private async Task<bool> TryCheck(NavidromeCredentials credentials, NavidromeSong song)
        {
            try
            {
                var loudness = song.TaggedLoudness() ?? await Measure(credentials, song);
                await Save(song, loudness);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, $"[Loudness] Couldn't check {song.Title} ({song.Id})");
                return false;
            }
        }

        private async Task<double?> Measure(NavidromeCredentials credentials, NavidromeSong song)
        {
            // The original file: transcoding it first would only cost Navidrome more work
            var stream = await navidromeClient.Stream(credentials, song.Id, 0, null, null);

            if (stream == null)
            {
                return null;
            }

            await using var content = stream.Content;
            return await loudnessMeter.Measure(content);
        }

        /// <summary>Inserts or updates in one statement: the hourly job and a player's request can reach the same song together</summary>
        private async Task Save(NavidromeSong song, double? loudness)
        {
            var checkedAt = timeProvider.GetUtcNow().UtcDateTime;

            await context.Database.ExecuteSqlAsync($"""
                INSERT INTO "SongLoudness" ("SongId", "LoudnessLufs", "FileSizeBytes", "CheckedAt")
                VALUES ({song.Id}, {loudness}, {song.Size}, {checkedAt})
                ON CONFLICT ("SongId") DO UPDATE
                SET "LoudnessLufs" = EXCLUDED."LoudnessLufs", "FileSizeBytes" = EXCLUDED."FileSizeBytes", "CheckedAt" = EXCLUDED."CheckedAt"
                """);
        }
    }
}
