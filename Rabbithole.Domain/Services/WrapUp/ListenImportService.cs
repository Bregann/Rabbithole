using Hangfire;
using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Serilog;

namespace Rabbithole.Domain.Services.WrapUp
{
    public class ListenImportService(AppDbContext context, IListenBrainzClient listenBrainzClient, IBackgroundJobClient backgroundJobClient, TimeProvider timeProvider) : IListenImportService
    {
        /// <summary>The most ListenBrainz returns at once</summary>
        public const int PageSize = 1000;

        /// <summary>Two years of very heavy listening; stops a misbehaving reply from paging forever</summary>
        private const int MaxPages = 200;

        public async Task ImportPendingListens()
        {
            var userIds = await context.Users
                .Where(x => x.ListenBrainzUsername != null && x.ListenBrainzImportedAt == null)
                .Select(x => x.Id)
                .ToArrayAsync();

            foreach (var userId in userIds)
            {
                backgroundJobClient.Enqueue<IListenImportService>(x => x.ImportListens(userId));
            }

            Log.Information($"[WrapUp] Queued ListenBrainz imports for {userIds.Length} users");
        }

        [AutomaticRetry(Attempts = 3)]
        public async Task ImportListens(int userId)
        {
            var username = await context.Users
                .Where(x => x.Id == userId)
                .Select(x => x.ListenBrainzUsername)
                .FirstOrDefaultAsync();

            if (username == null)
            {
                Log.Information($"[WrapUp] User {userId} has no ListenBrainz account linked, nothing to import");
                return;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;

            // This year and last, so a wrap-up looked at in January still has the whole year before. A day earlier
            // covers time zones ahead of UTC
            var from = new DateTime(now.Year - 1, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(-1);

            // Rabbithole's own listens reach ListenBrainz through Navidrome too; only copy what came before them
            var until = await context.Listens
                .Where(x => x.UserId == userId && x.Source == ListenSource.Rabbithole)
                .MinAsync(x => (DateTime?)x.ListenedAt) ?? now;

            var listens = await FetchListens(username, from, until);

            if (listens == null)
            {
                Log.Warning($"[WrapUp] ListenBrainz no longer has a user called {username}; nothing imported for user {userId}");
                await MarkImported(userId, username, now);
                return;
            }

            var rows = listens.Select(x => ToListen(userId, x)).OfType<Listen>().ToList();
            await using var transaction = await context.Database.BeginTransactionAsync();

            await context.Listens
                .Where(x => x.UserId == userId && x.Source == ListenSource.ListenBrainz)
                .ExecuteDeleteAsync();

            context.Listens.AddRange(rows);
            await context.SaveChangesAsync();
            await MarkImported(userId, username, now);
            await transaction.CommitAsync();

            Log.Information($"[WrapUp] Imported {rows.Count} ListenBrainz listens for user {userId}");
        }

        /// <summary>The user's listens between the two times, newest first; null when the ListenBrainz user doesn't exist</summary>
        private async Task<List<ListenBrainzListen>?> FetchListens(string username, DateTime from, DateTime until)
        {
            var fromSeconds = new DateTimeOffset(from).ToUnixTimeSeconds();
            var before = until;
            var listens = new List<ListenBrainzListen>();

            for (var page = 0; page < MaxPages; page++)
            {
                var listensPage = await listenBrainzClient.GetListens(username, before, PageSize);

                if (listensPage == null)
                {
                    return page == 0 ? null : listens;
                }

                if (listensPage.Length == 0)
                {
                    break;
                }

                listens.AddRange(listensPage.Where(x => x.ListenedAt >= fromSeconds));

                var oldest = DateTimeOffset.FromUnixTimeSeconds(listensPage.Min(x => x.ListenedAt)).UtcDateTime;

                // Stop once the page reaches back past the start, or if ListenBrainz stops going further back
                if (oldest < from || oldest >= before)
                {
                    break;
                }

                before = oldest;
            }

            return listens;
        }

        /// <summary>Only marks the import done if the user still has the same account linked; a new link queues its own import</summary>
        private async Task MarkImported(int userId, string username, DateTime now)
        {
            await context.Users
                .Where(x => x.Id == userId && x.ListenBrainzUsername == username)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ListenBrainzImportedAt, now));
        }

        private static Listen? ToListen(int userId, ListenBrainzListen listen)
        {
            var track = listen.TrackMetadata;

            if (string.IsNullOrWhiteSpace(track?.TrackName) || string.IsNullOrWhiteSpace(track.ArtistName))
            {
                return null;
            }

            var info = track.AdditionalInfo;
            var seconds = info?.DurationMs / 1000 ?? info?.Duration;
            var recordingMbid = track.MbidMapping?.RecordingMbid ?? info?.RecordingMbid;

            return new Listen
            {
                UserId = userId,
                ListenedAt = DateTimeOffset.FromUnixTimeSeconds(listen.ListenedAt).UtcDateTime,
                Source = ListenSource.ListenBrainz,
                Title = track.TrackName.Trim().Truncate(512),
                ArtistName = track.ArtistName.Trim().Truncate(512),
                AlbumName = string.IsNullOrWhiteSpace(track.ReleaseName) ? null : track.ReleaseName.Trim().Truncate(512),
                DurationSeconds = seconds >= 1 && seconds < 24 * 60 * 60 ? (int)Math.Round(seconds.Value) : null,
                RecordingMbid = recordingMbid?.Length <= 36 ? recordingMbid : null
            };
        }
    }
}
