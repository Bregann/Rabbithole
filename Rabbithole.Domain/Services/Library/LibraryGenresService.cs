using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Api.Library;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Library
{
    /// <summary>
    /// Browsing the library by genre: the genre list, and one genre's albums and songs. A genre's shuffle leaves out what the
    /// user marked "Not for me", as the library shuffle does
    /// </summary>
    public class LibraryGenresService(
        INavidromeClient navidromeClient,
        IBlocklistService blocklistService,
        ICurrentUserHelper currentUserHelper) : ILibraryGenresService
    {
        private const int MaxPageSize = 500;
        private const int ShuffleSize = 200;

        public async Task<GetGenresDto> GetGenres()
        {
            var credentials = await currentUserHelper.GetCredentials();
            var genres = await navidromeClient.GetGenres(credentials);

            return new GetGenresDto
            {
                Genres = [.. genres
                    .Where(x => !string.IsNullOrWhiteSpace(x.Value) && x.SongCount > 0)
                    .OrderByDescending(x => x.SongCount)
                    .ThenBy(x => x.Value)
                    .Select(x => new GenreItem { Name = x.Value, SongCount = x.SongCount, AlbumCount = x.AlbumCount })]
            };
        }

        public async Task<Result<GetGenreDto>> GetGenre(string genre)
        {
            if (string.IsNullOrWhiteSpace(genre))
            {
                return Result.Fail<GetGenreDto>("Choose a genre");
            }

            var credentials = await currentUserHelper.GetCredentials();
            var genres = await navidromeClient.GetGenres(credentials);

            // A link may carry the genre in a different case from the tags, so fall back to a case-insensitive match
            var match = genres.FirstOrDefault(x => x.Value == genre)
                ?? genres.FirstOrDefault(x => string.Equals(x.Value, genre, StringComparison.OrdinalIgnoreCase));

            if (match == null)
            {
                return Result.NotFoundFail<GetGenreDto>("Genre not found");
            }

            return Result.Ok(new GetGenreDto { Name = match.Value, SongCount = match.SongCount, AlbumCount = match.AlbumCount });
        }

        public async Task<Result<GetAlbumsDto>> GetGenreAlbums(string genre, int offset, int size)
        {
            var invalid = Validate(genre, offset, size);

            if (invalid != null)
            {
                return Result.Fail<GetAlbumsDto>(invalid);
            }

            var credentials = await currentUserHelper.GetCredentials();
            var albums = await navidromeClient.GetAlbumsByGenre(credentials, genre, size, offset);

            return Result.Ok(new GetAlbumsDto
            {
                Albums = [.. albums.Select(x => x.ToAlbumSummaryItem())],
                HasMore = albums.Length == size
            });
        }

        public async Task<Result<GetGenreSongsDto>> GetGenreSongs(string genre, int offset, int size)
        {
            var invalid = Validate(genre, offset, size);

            if (invalid != null)
            {
                return Result.Fail<GetGenreSongsDto>(invalid);
            }

            var credentials = await currentUserHelper.GetCredentials();
            var songs = await navidromeClient.GetSongsByGenre(credentials, genre, size, offset);

            return Result.Ok(new GetGenreSongsDto
            {
                Songs = [.. songs.Select(x => x.ToSongItem())],
                HasMore = songs.Length == size
            });
        }

        public async Task<Result<GetGenreShuffleDto>> GetGenreShuffle(string genre)
        {
            if (string.IsNullOrWhiteSpace(genre))
            {
                return Result.Fail<GetGenreShuffleDto>("Choose a genre");
            }

            var credentials = await currentUserHelper.GetCredentials();
            var blocklist = await blocklistService.GetBlocklist();
            var songs = (await navidromeClient.GetRandomSongs(credentials, ShuffleSize, genre, null, null)).Where(x => !blocklist.IsBlocked(x)).ToArray();

            if (songs.Length == 0)
            {
                return Result.NotFoundFail<GetGenreShuffleDto>("There are no songs in this genre");
            }

            return Result.Ok(new GetGenreShuffleDto { Songs = [.. songs.Select(x => x.ToSongItem())] });
        }

        private static string? Validate(string genre, int offset, int size)
        {
            if (string.IsNullOrWhiteSpace(genre))
            {
                return "Choose a genre";
            }

            if (offset < 0 || size < 1 || size > MaxPageSize)
            {
                return $"Page size must be between 1 and {MaxPageSize}";
            }

            return null;
        }
    }
}
