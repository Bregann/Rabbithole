using Rabbithole.Domain.DTOs.WrapUp.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.WrapUp;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.WrapUp
{
    public class WrapUpService(IListenHistoryService listenHistoryService, IWrapUpStatsCalculator statsCalculator, IWrapUpLibraryService wrapUpLibraryService, TimeProvider timeProvider) : IWrapUpService
    {
        public const int TopSongCount = 10;
        public const int TopCount = 5;

        /// <summary>Nothing was listened to in Rabbithole (or copied from ListenBrainz) before this</summary>
        private const int FirstYear = 2000;

        public async Task<GetWrapUpYearsDto> GetWrapUpYears(string? timeZone)
        {
            return new GetWrapUpYearsDto
            {
                Years = await listenHistoryService.GetYears(timeZone.ToTimeZone()),
                ImportingListenBrainz = await listenHistoryService.IsImportingListenBrainz()
            };
        }

        public async Task<Result<GetWrapUpDto>> GetWrapUp(int year, string? timeZone)
        {
            var zone = timeZone.ToTimeZone();
            var currentYear = zone.CurrentYear(timeProvider.GetUtcNow().UtcDateTime);

            if (year < FirstYear || year > currentYear)
            {
                return Result.Fail<GetWrapUpDto>($"There's no wrap-up for {year}");
            }

            var listens = await listenHistoryService.GetListens(year, zone);
            var stats = statsCalculator.Calculate(listens, zone, TopSongCount, TopCount);

            var songs = await wrapUpLibraryService.FindSongs(stats.TopSongs);
            var albums = await wrapUpLibraryService.FindAlbums(stats.TopAlbums);
            var artists = await wrapUpLibraryService.FindArtists(stats.TopArtists);

            return Result.Ok(new GetWrapUpDto
            {
                Year = year,
                IsFinished = year < currentYear,
                ListenCount = stats.ListenCount,
                Minutes = stats.Minutes,
                SongCount = stats.SongCount,
                ArtistCount = stats.ArtistCount,
                AlbumCount = stats.AlbumCount,
                DaysListened = stats.DaysListened,
                TopSongs = [.. stats.TopSongs.Select((x, index) => new WrapUpTopSongItem
                {
                    Title = x.Title,
                    ArtistName = x.ArtistName,
                    AlbumName = x.AlbumName,
                    ListenCount = x.ListenCount,
                    Minutes = ToMinutes(x.Seconds),
                    Song = songs[index]
                })],
                TopAlbums = [.. stats.TopAlbums.Select((x, index) => new WrapUpTopAlbumItem
                {
                    Name = x.Name,
                    ArtistName = x.ArtistName,
                    ListenCount = x.ListenCount,
                    Minutes = ToMinutes(x.Seconds),
                    Album = albums[index]
                })],
                TopArtists = [.. stats.TopArtists.Select((x, index) => new WrapUpTopArtistItem
                {
                    Name = x.Name,
                    ListenCount = x.ListenCount,
                    Minutes = ToMinutes(x.Seconds),
                    Artist = artists[index]
                })],
                Months = stats.Months,
                HourMinutes = stats.HourMinutes,
                WeekdayMinutes = stats.WeekdayMinutes,
                BusiestDay = stats.BusiestDay,
                LongestStreak = stats.LongestStreak,
                FirstListen = stats.FirstListen
            });
        }

        private static int ToMinutes(int seconds) => (int)Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero);
    }
}
