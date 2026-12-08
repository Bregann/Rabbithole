using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.DTOs.WrapUp.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.WrapUp;

namespace Rabbithole.Domain.Helpers.WrapUp
{
    /// <summary>
    /// Songs, albums and artists are grouped through the shared name normalisation, so a listen played in Rabbithole and
    /// one copied from ListenBrainz count as the same song. A listen with no length counts as the average of the rest.
    /// </summary>
    public class WrapUpStatsCalculator : IWrapUpStatsCalculator
    {
        /// <summary>Used for listens with no length when none of the year's listens has one</summary>
        private const int FallbackDurationSeconds = 210;

        private record Item(ListenRecord Listen, DateTime Local, int Seconds, string ArtistKey, string SongKey, string? AlbumKey);

        public WrapUpStats Calculate(IReadOnlyList<ListenRecord> listens, TimeZoneInfo zone, int topSongCount, int topCount)
        {
            var known = listens.Where(x => x.DurationSeconds > 0).Select(x => x.DurationSeconds!.Value).ToArray();
            var averageSeconds = known.Length > 0 ? (int)Math.Round(known.Average()) : FallbackDurationSeconds;

            var items = listens
                .OrderBy(x => x.ListenedAt)
                .Select(x => ToItem(x, zone, averageSeconds))
                .ToArray();

            var days = items
                .GroupBy(x => DateOnly.FromDateTime(x.Local))
                .Select(x => new WrapUpDayItem { Date = x.Key, ListenCount = x.Count(), Minutes = ToMinutes(x.Sum(item => item.Seconds)) })
                .ToArray();

            return new WrapUpStats
            {
                ListenCount = items.Length,
                Minutes = ToMinutes(items.Sum(x => x.Seconds)),
                SongCount = items.Select(x => x.SongKey).Distinct().Count(),
                ArtistCount = items.Select(x => x.ArtistKey).Distinct().Count(),
                AlbumCount = items.Where(x => x.AlbumKey != null).Select(x => x.AlbumKey).Distinct().Count(),
                DaysListened = days.Length,
                TopSongs = TopSongs(items, topSongCount),
                TopAlbums = TopAlbums(items, topCount),
                TopArtists = TopArtists(items, topCount),
                Months = [.. Enumerable.Range(1, 12).Select(month =>
                {
                    var inMonth = items.Where(x => x.Local.Month == month).ToArray();
                    return new WrapUpMonthItem { Month = month, ListenCount = inMonth.Length, Minutes = ToMinutes(inMonth.Sum(x => x.Seconds)) };
                })],
                HourMinutes = [.. Enumerable.Range(0, 24).Select(hour => ToMinutes(items.Where(x => x.Local.Hour == hour).Sum(x => x.Seconds)))],
                WeekdayMinutes = [.. Enumerable.Range(0, 7).Select(day => ToMinutes(items.Where(x => MondayFirst(x.Local.DayOfWeek) == day).Sum(x => x.Seconds)))],
                BusiestDay = days.OrderByDescending(x => x.Minutes).ThenByDescending(x => x.ListenCount).ThenBy(x => x.Date).FirstOrDefault(),
                LongestStreak = LongestStreak([.. days.Select(x => x.Date).Order()]),
                FirstListen = items.Length == 0 ? null : new WrapUpFirstListenItem
                {
                    Title = items[0].Listen.Title,
                    ArtistName = items[0].Listen.ArtistName,
                    ListenedAt = DateTime.SpecifyKind(items[0].Listen.ListenedAt, DateTimeKind.Utc)
                }
            };
        }

        private static Item ToItem(ListenRecord listen, TimeZoneInfo zone, int averageSeconds)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(listen.ListenedAt, DateTimeKind.Utc), zone);
            var artistKey = Key(listen.ArtistName.NormaliseArtistName(), listen.ArtistName);
            var songKey = $"{artistKey}|{Key(listen.Title.NormaliseTitle(), listen.Title)}";
            var albumKey = string.IsNullOrWhiteSpace(listen.AlbumName) ? null : $"{artistKey}|{Key(listen.AlbumName.NormaliseTitle(), listen.AlbumName)}";
            var seconds = listen.DurationSeconds > 0 ? listen.DurationSeconds.Value : averageSeconds;

            return new Item(listen, local, seconds, artistKey, songKey, albumKey);
        }

        /// <summary>The normalised name, or the plain lowercased one when normalising leaves nothing (a name that's all punctuation)</summary>
        private static string Key(string normalised, string original)
        {
            return normalised.Length > 0 ? normalised : original.Trim().ToLowerInvariant();
        }

        private static WrapUpSongGroup[] TopSongs(Item[] items, int count)
        {
            return [.. Rank(items.GroupBy(x => x.SongKey), count).Select(group =>
            {
                var latest = group[^1].Listen;

                return new WrapUpSongGroup
                {
                    Title = latest.Title,
                    ArtistName = latest.ArtistName,
                    AlbumName = latest.AlbumName,
                    ListenCount = group.Length,
                    Seconds = group.Sum(x => x.Seconds),
                    SongId = group.LastOrDefault(x => x.Listen.SongId != null)?.Listen.SongId,
                    RecordingMbid = group.LastOrDefault(x => x.Listen.RecordingMbid != null)?.Listen.RecordingMbid
                };
            })];
        }

        private static WrapUpAlbumGroup[] TopAlbums(Item[] items, int count)
        {
            return [.. Rank(items.Where(x => x.AlbumKey != null).GroupBy(x => x.AlbumKey!), count).Select(group =>
            {
                var latest = group[^1].Listen;

                return new WrapUpAlbumGroup
                {
                    Name = latest.AlbumName!,
                    ArtistName = latest.ArtistName,
                    ListenCount = group.Length,
                    Seconds = group.Sum(x => x.Seconds),
                    AlbumId = group.LastOrDefault(x => x.Listen.AlbumId != null)?.Listen.AlbumId
                };
            })];
        }

        private static WrapUpArtistGroup[] TopArtists(Item[] items, int count)
        {
            return [.. Rank(items.GroupBy(x => x.ArtistKey), count).Select(group => new WrapUpArtistGroup
            {
                Name = group[^1].Listen.ArtistName,
                ListenCount = group.Length,
                Seconds = group.Sum(x => x.Seconds),
                ArtistId = group.LastOrDefault(x => x.Listen.ArtistId != null)?.Listen.ArtistId
            })];
        }

        /// <summary>Most listens first, then most time, then whichever was listened to first; each group oldest listen first</summary>
        private static IEnumerable<Item[]> Rank(IEnumerable<IGrouping<string, Item>> groups, int count)
        {
            return groups
                .Select(x => x.ToArray())
                .OrderByDescending(x => x.Length)
                .ThenByDescending(x => x.Sum(item => item.Seconds))
                .ThenBy(x => x[0].Listen.ListenedAt)
                .Take(count);
        }

        private static WrapUpStreakItem? LongestStreak(DateOnly[] dates)
        {
            if (dates.Length == 0)
            {
                return null;
            }

            var bestStart = dates[0];
            var bestLength = 1;
            var start = dates[0];
            var length = 1;

            for (var i = 1; i < dates.Length; i++)
            {
                if (dates[i] == dates[i - 1].AddDays(1))
                {
                    length++;
                }
                else
                {
                    start = dates[i];
                    length = 1;
                }

                if (length > bestLength)
                {
                    bestStart = start;
                    bestLength = length;
                }
            }

            return new WrapUpStreakItem { Days = bestLength, StartDate = bestStart, EndDate = bestStart.AddDays(bestLength - 1) };
        }

        private static int MondayFirst(DayOfWeek day) => ((int)day + 6) % 7;

        private static int ToMinutes(int seconds) => (int)Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero);
    }
}
