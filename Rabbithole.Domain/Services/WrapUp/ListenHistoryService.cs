using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.DTOs.WrapUp.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Auth;

namespace Rabbithole.Domain.Services.WrapUp
{
    public class ListenHistoryService(AppDbContext context, ICurrentUserHelper currentUserHelper) : IListenHistoryService
    {
        public async Task<WrapUpYearItem[]> GetYears(TimeZoneInfo zone)
        {
            var userId = currentUserHelper.UserId;

            // Years are counted in the listener's time zone, so the grouping is done here rather than in Postgres
            var times = await context.Listens
                .Where(x => x.UserId == userId)
                .Select(x => x.ListenedAt)
                .ToArrayAsync();

            return [.. times
                .GroupBy(x => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(x, DateTimeKind.Utc), zone).Year)
                .OrderByDescending(x => x.Key)
                .Select(x => new WrapUpYearItem { Year = x.Key, ListenCount = x.Count() })];
        }

        public async Task<ListenRecord[]> GetListens(int year, TimeZoneInfo zone)
        {
            var userId = currentUserHelper.UserId;
            var from = zone.StartOfYearUtc(year);
            var to = zone.StartOfYearUtc(year + 1);

            return await context.Listens
                .Where(x => x.UserId == userId && x.ListenedAt >= from && x.ListenedAt < to)
                .OrderBy(x => x.ListenedAt)
                .Select(x => new ListenRecord
                {
                    ListenedAt = x.ListenedAt,
                    Title = x.Title,
                    ArtistName = x.ArtistName,
                    AlbumName = x.AlbumName,
                    DurationSeconds = x.DurationSeconds,
                    SongId = x.SongId,
                    AlbumId = x.AlbumId,
                    ArtistId = x.ArtistId,
                    RecordingMbid = x.RecordingMbid
                })
                .ToArrayAsync();
        }

        public async Task<bool> IsImportingListenBrainz()
        {
            var userId = currentUserHelper.UserId;
            return await context.Users.AnyAsync(x => x.Id == userId && x.ListenBrainzUsername != null && x.ListenBrainzImportedAt == null);
        }
    }
}
