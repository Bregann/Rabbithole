using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Domain.MockListenBrainz
{
    /// <summary>
    /// A made-up listening history for the mock ListenBrainz: about a year and a half of listens, mostly to songs in the
    /// mock library (favourites most) and some to songs it doesn't have. Evenings and weekends are busiest, and there are
    /// a few quiet days, so the wrap-up has a peak hour, a busiest day and a streak to show. The same for every user.
    /// </summary>
    public static class MockListenHistory
    {
        private const int Days = 550;

        private record MockListen(DateTime ListenedAt, string Title, string Artist, string Album, int DurationSeconds);

        // Weighted towards the evening, with a lunchtime bump and a few late nights
        private static readonly int[] _hourWeights = [2, 1, 1, 0, 0, 0, 1, 3, 5, 4, 3, 3, 5, 4, 3, 3, 4, 6, 8, 9, 10, 9, 7, 4];

        private static readonly Lazy<MockListen[]> _listens = new(Build);

        /// <summary>Up to count listens from before the given time, newest first</summary>
        public static ListenBrainzListen[] Before(DateTime before, int count)
        {
            return [.. _listens.Value
                .Where(x => x.ListenedAt < before)
                .Take(count)
                .Select(x => new ListenBrainzListen
                {
                    ListenedAt = new DateTimeOffset(x.ListenedAt).ToUnixTimeSeconds(),
                    TrackMetadata = new ListenBrainzListenMetadata
                    {
                        TrackName = x.Title,
                        ArtistName = x.Artist,
                        ReleaseName = x.Album,
                        AdditionalInfo = new ListenBrainzAdditionalInfo { DurationMs = x.DurationSeconds * 1000 }
                    }
                })];
        }

        private static MockListen[] Build()
        {
            var library = new MockLibraryData();
            var tracks = library.Songs
                .Select(x => (Title: x.Title, Artist: x.Artist ?? "", Album: x.Album ?? "", x.Duration, Weight: 4 + (x.PlayCount ?? 0)))
                .Concat(MockListenBrainzData.Playlists
                    .SelectMany(x => x.Tracks)
                    .Where(x => !library.Songs.Any(song => song.Title == x.Title))
                    .DistinctBy(x => x.Title)
                    .Select(x => (x.Title, x.Artist, x.Album, Duration: x.DurationSeconds, Weight: 3)))
                .ToArray();

            var totalWeight = tracks.Sum(x => x.Weight);
            var random = new Random(2026);
            var today = DateTime.UtcNow.Date;
            var listens = new List<MockListen>();

            for (var day = today.AddDays(-Days); day <= today; day = day.AddDays(1))
            {
                // One day in eight is quiet; weekends get more
                if (random.Next(8) == 0)
                {
                    continue;
                }

                var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
                var count = random.Next(weekend ? 8 : 3, weekend ? 26 : 16);

                for (var i = 0; i < count; i++)
                {
                    var track = Pick(tracks, totalWeight, random);
                    var listenedAt = day.AddHours(PickHour(random)).AddMinutes(random.Next(60)).AddSeconds(random.Next(60));
                    listens.Add(new MockListen(listenedAt, track.Title, track.Artist, track.Album, track.Duration));
                }
            }

            return [.. listens.OrderByDescending(x => x.ListenedAt)];
        }

        private static (string Title, string Artist, string Album, int Duration, int Weight) Pick(
            (string Title, string Artist, string Album, int Duration, int Weight)[] tracks, int totalWeight, Random random)
        {
            var roll = random.Next(totalWeight);

            foreach (var track in tracks)
            {
                roll -= track.Weight;

                if (roll < 0)
                {
                    return track;
                }
            }

            return tracks[^1];
        }

        private static int PickHour(Random random)
        {
            var roll = random.Next(_hourWeights.Sum());

            for (var hour = 0; hour < _hourWeights.Length; hour++)
            {
                roll -= _hourWeights[hour];

                if (roll < 0)
                {
                    return hour;
                }
            }

            return 20;
        }
    }
}
