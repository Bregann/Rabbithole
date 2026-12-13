using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.Helpers.WrapUp;

namespace Rabbithole.Tests.Helpers.WrapUp
{
    [TestFixture]
    public class WrapUpStatsCalculatorTests
    {
        private WrapUpStatsCalculator _calculator = null!;

        [SetUp]
        public void SetUp()
        {
            _calculator = new WrapUpStatsCalculator();
        }

        private static ListenRecord Listen(DateTime listenedAt, string title = "Harbour Lights", string artist = "The Lowlands", string? album = "Paper Moons",
            int? seconds = 180, string? songId = null, string? albumId = null, string? artistId = null) => new()
            {
                ListenedAt = DateTime.SpecifyKind(listenedAt, DateTimeKind.Utc),
                Title = title,
                ArtistName = artist,
                AlbumName = album,
                DurationSeconds = seconds,
                SongId = songId,
                AlbumId = albumId,
                ArtistId = artistId
            };

        private WrapUpStats Calculate(params ListenRecord[] listens) => _calculator.Calculate(listens, TimeZoneInfo.Utc, 10, 5);

        [Test]
        public void Calculate_WhenNoListens_ShouldReturnZerosAndEmptyBuckets()
        {
            // Act
            var stats = Calculate();

            // Assert
            Assert.That(stats.ListenCount, Is.Zero);
            Assert.That(stats.Minutes, Is.Zero);
            Assert.That(stats.TopSongs, Is.Empty);
            Assert.That(stats.Months, Has.Length.EqualTo(12));
            Assert.That(stats.Months.Select(x => x.Month), Is.EqualTo(Enumerable.Range(1, 12)));
            Assert.That(stats.HourMinutes, Has.Length.EqualTo(24).And.All.Zero);
            Assert.That(stats.WeekdayMinutes, Has.Length.EqualTo(7).And.All.Zero);
            Assert.That(stats.BusiestDay, Is.Null);
            Assert.That(stats.LongestStreak, Is.Null);
            Assert.That(stats.FirstListen, Is.Null);
        }

        [Test]
        public void Calculate_WithListens_ShouldCountTotals()
        {
            // Act
            var stats = Calculate(
                Listen(new DateTime(2026, 3, 1, 10, 0, 0), seconds: 240),
                Listen(new DateTime(2026, 3, 1, 11, 0, 0), seconds: 240),
                Listen(new DateTime(2026, 3, 2, 9, 0, 0), "Tidewater", "Marlow Pike", "Saltwater Hymns", 150),
                Listen(new DateTime(2026, 3, 5, 9, 0, 0), "Single", "Marlow Pike", null, 90));

            // Assert
            Assert.That(stats.ListenCount, Is.EqualTo(4));
            Assert.That(stats.Minutes, Is.EqualTo(12));
            Assert.That(stats.SongCount, Is.EqualTo(3));
            Assert.That(stats.ArtistCount, Is.EqualTo(2));
            Assert.That(stats.AlbumCount, Is.EqualTo(2), "a listen with no album doesn't count as one");
            Assert.That(stats.DaysListened, Is.EqualTo(3));
        }

        [Test]
        public void Calculate_WhenSourcesSpellASongDifferently_ShouldCountItOnce()
        {
            // Act
            var stats = Calculate(
                Listen(new DateTime(2026, 1, 1, 10, 0, 0), "Help! - Remastered 2009", "The Beatles", "Help!"),
                Listen(new DateTime(2026, 1, 2, 10, 0, 0), "Help!", "Beatles", "Help! (Remastered)", songId: "s-1", albumId: "al-1", artistId: "ar-1"),
                Listen(new DateTime(2026, 1, 3, 10, 0, 0), "Help!", "the beatles", "Help!"));

            // Assert
            Assert.That(stats.TopSongs, Has.Length.EqualTo(1));
            Assert.That(stats.TopSongs[0].ListenCount, Is.EqualTo(3));
            Assert.That(stats.TopSongs[0].SongId, Is.EqualTo("s-1"), "the id comes from whichever listen had one");
            Assert.That(stats.TopSongs[0].Title, Is.EqualTo("Help!"), "named as the latest listen spelled it");
            Assert.That(stats.TopArtists, Has.Length.EqualTo(1));
            Assert.That(stats.TopArtists[0].ArtistId, Is.EqualTo("ar-1"));
            Assert.That(stats.TopAlbums, Has.Length.EqualTo(1));
            Assert.That(stats.TopAlbums[0].ListenCount, Is.EqualTo(3));
            Assert.That(stats.TopAlbums[0].AlbumId, Is.EqualTo("al-1"));
        }

        [Test]
        public void Calculate_WhenSomeListensHaveNoLength_ShouldCountThemAsTheAverage()
        {
            // Act
            var stats = Calculate(
                Listen(new DateTime(2026, 1, 1, 10, 0, 0), seconds: 120),
                Listen(new DateTime(2026, 1, 1, 11, 0, 0), seconds: 240),
                Listen(new DateTime(2026, 1, 1, 12, 0, 0), seconds: null));

            // Assert
            Assert.That(stats.Minutes, Is.EqualTo(9));
        }

        [Test]
        public void Calculate_WhenNoListenHasALength_ShouldCountEachAsThreeAndAHalfMinutes()
        {
            // Act
            var stats = Calculate(
                Listen(new DateTime(2026, 1, 1, 10, 0, 0), seconds: null),
                Listen(new DateTime(2026, 1, 1, 11, 0, 0), seconds: null));

            // Assert
            Assert.That(stats.Minutes, Is.EqualTo(7));
        }

        [Test]
        public void Calculate_ShouldRankByListensThenByTime()
        {
            // Act
            var stats = Calculate(
                Listen(new DateTime(2026, 1, 1, 10, 0, 0), "Short", seconds: 60),
                Listen(new DateTime(2026, 1, 1, 10, 5, 0), "Short", seconds: 60),
                Listen(new DateTime(2026, 1, 1, 10, 10, 0), "Long", seconds: 300),
                Listen(new DateTime(2026, 1, 1, 10, 20, 0), "Long", seconds: 300),
                Listen(new DateTime(2026, 1, 1, 10, 30, 0), "Most", seconds: 60),
                Listen(new DateTime(2026, 1, 1, 10, 35, 0), "Most", seconds: 60),
                Listen(new DateTime(2026, 1, 1, 10, 40, 0), "Most", seconds: 60));

            // Assert
            Assert.That(stats.TopSongs.Select(x => x.Title), Is.EqualTo(new[] { "Most", "Long", "Short" }));
            Assert.That(stats.TopSongs[1].Seconds, Is.EqualTo(600));
        }

        [Test]
        public void Calculate_ShouldOnlyReturnTheTopCounts()
        {
            // Arrange
            var listens = Enumerable.Range(0, 20).Select(i => Listen(new DateTime(2026, 1, 1, 0, i, 0), $"Song {i}", $"Artist {i}", $"Album {i}")).ToArray();

            // Act
            var stats = _calculator.Calculate(listens, TimeZoneInfo.Utc, 3, 2);

            // Assert
            Assert.That(stats.TopSongs, Has.Length.EqualTo(3));
            Assert.That(stats.TopAlbums, Has.Length.EqualTo(2));
            Assert.That(stats.TopArtists, Has.Length.EqualTo(2));
            Assert.That(stats.SongCount, Is.EqualTo(20));
        }

        [Test]
        public void Calculate_ShouldCountHoursDaysAndMonthsInTheTimeZone()
        {
            // Arrange: 23:30 UTC on Sunday 31 May is 08:30 on Monday 1 June in Tokyo
            var tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
            var listens = new[] { Listen(new DateTime(2026, 5, 31, 23, 30, 0), seconds: 600) };

            // Act
            var stats = _calculator.Calculate(listens, tokyo, 10, 5);

            // Assert
            Assert.That(stats.HourMinutes[8], Is.EqualTo(10));
            Assert.That(stats.WeekdayMinutes[0], Is.EqualTo(10), "Monday comes first");
            Assert.That(stats.Months[5].Minutes, Is.EqualTo(10), "June");
            Assert.That(stats.BusiestDay!.Date, Is.EqualTo(new DateOnly(2026, 6, 1)));
            Assert.That(stats.FirstListen!.ListenedAt, Is.EqualTo(new DateTime(2026, 5, 31, 23, 30, 0, DateTimeKind.Utc)), "times go back as UTC");
        }

        [Test]
        public void Calculate_ShouldFindTheBusiestDayAndLongestStreak()
        {
            // Act: 1-3 March in a row, then 10-11 March, with 10 March the busiest
            var stats = Calculate(
                Listen(new DateTime(2026, 3, 1, 10, 0, 0)),
                Listen(new DateTime(2026, 3, 2, 10, 0, 0)),
                Listen(new DateTime(2026, 3, 3, 10, 0, 0)),
                Listen(new DateTime(2026, 3, 10, 10, 0, 0)),
                Listen(new DateTime(2026, 3, 10, 11, 0, 0)),
                Listen(new DateTime(2026, 3, 10, 12, 0, 0)),
                Listen(new DateTime(2026, 3, 11, 10, 0, 0)));

            // Assert
            Assert.That(stats.BusiestDay!.Date, Is.EqualTo(new DateOnly(2026, 3, 10)));
            Assert.That(stats.BusiestDay.ListenCount, Is.EqualTo(3));
            Assert.That(stats.BusiestDay.Minutes, Is.EqualTo(9));
            Assert.That(stats.LongestStreak!.Days, Is.EqualTo(3));
            Assert.That(stats.LongestStreak.StartDate, Is.EqualTo(new DateOnly(2026, 3, 1)));
            Assert.That(stats.LongestStreak.EndDate, Is.EqualTo(new DateOnly(2026, 3, 3)));
        }

        [Test]
        public void Calculate_ShouldReturnTheFirstListenOfTheYear()
        {
            // Act
            var stats = Calculate(
                Listen(new DateTime(2026, 2, 1, 10, 0, 0), "Later"),
                Listen(new DateTime(2026, 1, 1, 0, 5, 0), "First", "Ada Wren"));

            // Assert
            Assert.That(stats.FirstListen!.Title, Is.EqualTo("First"));
            Assert.That(stats.FirstListen.ArtistName, Is.EqualTo("Ada Wren"));
        }

        [Test]
        public void Calculate_WhenANameIsAllPunctuation_ShouldStillKeepItApart()
        {
            // Act
            var stats = Calculate(
                Listen(new DateTime(2026, 1, 1, 10, 0, 0), "Song", "!!!"),
                Listen(new DateTime(2026, 1, 1, 11, 0, 0), "Song", "???"));

            // Assert
            Assert.That(stats.ArtistCount, Is.EqualTo(2));
        }
    }
}
