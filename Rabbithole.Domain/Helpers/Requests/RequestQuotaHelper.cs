using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Settings;

namespace Rabbithole.Domain.Helpers.Requests
{
    /// <summary>
    /// Counts someone's requests over the last seven days (a rolling week, so there's no Monday rush). The limit is the
    /// LidarrWeeklyRequestLimit setting: 5 without it, and 0 turns it off.
    /// </summary>
    public class RequestQuotaHelper(AppDbContext context, IEnvironmentalSettingHelper environmentalSettingHelper, TimeProvider timeProvider) : IRequestQuotaHelper
    {
        public const int DefaultWeeklyLimit = 5;

        private static readonly TimeSpan _window = TimeSpan.FromDays(7);

        public async Task<RequestAllowance> GetAllowance(int userId)
        {
            var limit = GetLimit();
            var windowStart = timeProvider.GetUtcNow().UtcDateTime - _window;

            var recent = await context.MusicRequests
                .Where(x => x.UserId == userId && x.RequestedAt > windowStart)
                .OrderBy(x => x.RequestedAt)
                .Select(x => x.RequestedAt)
                .ToArrayAsync();

            return new RequestAllowance
            {
                WeeklyLimit = limit,
                UsedThisWeek = recent.Length,
                NextFreeAt = limit != null && recent.Length >= limit ? recent[recent.Length - limit.Value] + _window : null
            };
        }

        private int? GetLimit()
        {
            string value;

            try
            {
                value = environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.LidarrWeeklyRequestLimit);
            }
            catch (KeyNotFoundException)
            {
                return DefaultWeeklyLimit;
            }

            if (!int.TryParse(value, out var limit) || limit < 0)
            {
                return DefaultWeeklyLimit;
            }

            return limit == 0 ? null : limit;
        }
    }
}
