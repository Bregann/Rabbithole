using Rabbithole.Domain.DTOs.WrapUp.Responses;

namespace Rabbithole.Domain.DTOs.WrapUp
{
    /// <summary>What the wrap-up works out from a year's listens, before the top songs, albums and artists are found in the library</summary>
    public class WrapUpStats
    {
        public required int ListenCount { get; init; }
        public required int Minutes { get; init; }
        public required int SongCount { get; init; }
        public required int ArtistCount { get; init; }
        public required int AlbumCount { get; init; }
        public required int DaysListened { get; init; }

        public WrapUpSongGroup[] TopSongs { get; init; } = [];
        public WrapUpAlbumGroup[] TopAlbums { get; init; } = [];
        public WrapUpArtistGroup[] TopArtists { get; init; } = [];

        public WrapUpMonthItem[] Months { get; init; } = [];
        public int[] HourMinutes { get; init; } = [];
        public int[] WeekdayMinutes { get; init; } = [];
        public WrapUpDayItem? BusiestDay { get; init; }
        public WrapUpStreakItem? LongestStreak { get; init; }
        public WrapUpFirstListenItem? FirstListen { get; init; }
    }
}
