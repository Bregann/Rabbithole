using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Library;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Library
{
    /// <summary>Browsing the library by release year and decade</summary>
    public class LibraryYearsService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : ILibraryYearsService
    {
        private const int MinYear = 1;
        private const int MaxYear = 9999;
        private const int MaxPageSize = 500;

        // Subsonic can't count albums per year, so the overview reads every album with a year, a page at a time.
        // The cap stops a huge library turning one request into hundreds
        private const int ScanPageSize = 500;
        private const int MaxScanPages = 40;
        private const int CoversPerDecade = 4;

        // getRandomSongs returns at most 500
        private const int SongSampleSize = 500;

        public async Task<GetYearsDto> GetYears()
        {
            var credentials = await currentUserHelper.GetCredentials();
            var albums = new List<NavidromeAlbum>();

            for (var page = 0; page < MaxScanPages; page++)
            {
                var batch = await navidromeClient.GetAlbumsByYear(credentials, MinYear, MaxYear, ScanPageSize, page * ScanPageSize);
                albums.AddRange(batch);

                if (batch.Length < ScanPageSize)
                {
                    break;
                }
            }

            var decades = albums
                .Where(x => x.Year is >= MinYear and <= MaxYear)
                .DistinctBy(x => x.Id)
                .GroupBy(x => x.Year!.Value / 10 * 10)
                .OrderByDescending(x => x.Key)
                .Select(decade => new YearsDecadeItem
                {
                    Decade = decade.Key,
                    AlbumCount = decade.Count(),
                    CoverArtIds = [.. decade
                        .Where(x => x.CoverArt != null)
                        .OrderByDescending(x => x.PlayCount ?? 0)
                        .ThenBy(x => x.Name)
                        .Select(x => x.CoverArt!)
                        .Distinct()
                        .Take(CoversPerDecade)],
                    Years = [.. decade
                        .GroupBy(x => x.Year!.Value)
                        .OrderBy(x => x.Key)
                        .Select(year => new YearsYearItem { Year = year.Key, AlbumCount = year.Count() })]
                });

            return new GetYearsDto { Decades = [.. decades] };
        }

        public async Task<Result<GetAlbumsDto>> GetYearAlbums(int fromYear, int toYear, int offset, int size)
        {
            if (!IsValidRange(fromYear, toYear))
            {
                return Result.Fail<GetAlbumsDto>("That isn't a valid range of years");
            }

            if (offset < 0 || size < 1 || size > MaxPageSize)
            {
                return Result.Fail<GetAlbumsDto>($"Page size must be between 1 and {MaxPageSize}");
            }

            var credentials = await currentUserHelper.GetCredentials();
            var albums = await navidromeClient.GetAlbumsByYear(credentials, fromYear, toYear, size, offset);

            return Result.Ok(new GetAlbumsDto
            {
                Albums = [.. albums.Select(x => x.ToAlbumSummaryItem())],
                HasMore = albums.Length == size
            });
        }

        public async Task<Result<GetYearSongsDto>> GetYearSongs(int fromYear, int toYear)
        {
            if (!IsValidRange(fromYear, toYear))
            {
                return Result.Fail<GetYearSongsDto>("That isn't a valid range of years");
            }

            var credentials = await currentUserHelper.GetCredentials();
            var songs = await navidromeClient.GetRandomSongs(credentials, SongSampleSize, null, fromYear, toYear);

            return Result.Ok(new GetYearSongsDto
            {
                Songs = [.. songs
                    .OrderBy(x => x.Year ?? 0)
                    .ThenBy(x => x.Artist?.NormaliseArtistName())
                    .ThenBy(x => x.Album)
                    .ThenBy(x => x.DiscNumber ?? 0)
                    .ThenBy(x => x.Track ?? 0)
                    .Select(x => x.ToSongItem())],
                IsSample = songs.Length >= SongSampleSize
            });
        }

        private static bool IsValidRange(int fromYear, int toYear) => fromYear >= MinYear && toYear <= MaxYear && fromYear <= toYear;
    }
}
