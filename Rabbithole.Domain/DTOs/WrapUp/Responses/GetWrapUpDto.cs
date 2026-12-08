using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.WrapUp.Responses
{
    /// <summary>A year of listening, counted in the listener's time zone</summary>
    public class GetWrapUpDto
    {
        public required int Year { get; set; }

        /// <summary>False while the year is still going, so the app can say "so far"</summary>
        public required bool IsFinished { get; set; }

        public required int ListenCount { get; set; }
        public required int Minutes { get; set; }
        public required int SongCount { get; set; }
        public required int ArtistCount { get; set; }
        public required int AlbumCount { get; set; }
        public required int DaysListened { get; set; }

        public WrapUpTopArtistItem[] TopArtists { get; set; } = [];
        public WrapUpTopSongItem[] TopSongs { get; set; } = [];
        public WrapUpTopAlbumItem[] TopAlbums { get; set; } = [];

        /// <summary>January to December</summary>
        public WrapUpMonthItem[] Months { get; set; } = [];

        /// <summary>Minutes listened in each hour of the day, midnight first</summary>
        public int[] HourMinutes { get; set; } = [];

        /// <summary>Minutes listened on each day of the week, Monday first</summary>
        public int[] WeekdayMinutes { get; set; } = [];

        public WrapUpDayItem? BusiestDay { get; set; }
        public WrapUpStreakItem? LongestStreak { get; set; }
        public WrapUpFirstListenItem? FirstListen { get; set; }
    }

    public class WrapUpTopArtistItem
    {
        public required string Name { get; set; }
        public required int ListenCount { get; set; }
        public required int Minutes { get; set; }

        /// <summary>The artist in the library, when it's there</summary>
        public ArtistSummaryItem? Artist { get; set; }
    }

    public class WrapUpTopSongItem
    {
        public required string Title { get; set; }
        public required string ArtistName { get; set; }
        public string? AlbumName { get; set; }
        public required int ListenCount { get; set; }
        public required int Minutes { get; set; }

        /// <summary>The song in the library, when it's there, so it can be played</summary>
        public SongItem? Song { get; set; }
    }

    public class WrapUpTopAlbumItem
    {
        public required string Name { get; set; }
        public required string ArtistName { get; set; }
        public required int ListenCount { get; set; }
        public required int Minutes { get; set; }

        /// <summary>The album in the library, when it's there</summary>
        public AlbumSummaryItem? Album { get; set; }
    }

    public class WrapUpMonthItem
    {
        /// <summary>1 to 12</summary>
        public required int Month { get; set; }

        public required int ListenCount { get; set; }
        public required int Minutes { get; set; }
    }

    public class WrapUpDayItem
    {
        public required DateOnly Date { get; set; }
        public required int ListenCount { get; set; }
        public required int Minutes { get; set; }
    }

    public class WrapUpStreakItem
    {
        public required int Days { get; set; }
        public required DateOnly StartDate { get; set; }
        public required DateOnly EndDate { get; set; }
    }

    public class WrapUpFirstListenItem
    {
        public required string Title { get; set; }
        public required string ArtistName { get; set; }
        public required DateTime ListenedAt { get; set; }
    }
}
