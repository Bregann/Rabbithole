using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Library;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Library
{
    public class LibraryBrowseService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : ILibraryBrowseService
    {
        private const int MaxPageSize = 500;
        private const int PopularSongCount = 5;

        public async Task<Result<GetAlbumsDto>> GetAlbums(AlbumSort sort, int offset, int size)
        {
            if (offset < 0 || size < 1 || size > MaxPageSize)
            {
                return Result.Fail<GetAlbumsDto>($"Page size must be between 1 and {MaxPageSize}");
            }

            var type = sort switch
            {
                AlbumSort.Alphabetical => NavidromeAlbumListType.AlphabeticalByName,
                AlbumSort.RecentlyPlayed => NavidromeAlbumListType.Recent,
                AlbumSort.MostPlayed => NavidromeAlbumListType.Frequent,
                _ => NavidromeAlbumListType.Newest
            };

            var credentials = await currentUserHelper.GetCredentials();
            var albums = await navidromeClient.GetAlbumList(credentials, type, size, offset);

            return Result.Ok(new GetAlbumsDto
            {
                Albums = [.. albums.Select(x => x.ToAlbumSummaryItem())],
                HasMore = albums.Length == size
            });
        }

        public async Task<Result<GetAlbumDto>> GetAlbum(string albumId)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var album = await navidromeClient.GetAlbum(credentials, albumId);

            if (album == null)
            {
                return Result.NotFoundFail<GetAlbumDto>("Album not found");
            }

            return Result.Ok(new GetAlbumDto
            {
                Id = album.Id,
                Name = album.Name,
                ArtistName = album.Artist ?? "Unknown artist",
                ArtistId = album.ArtistId,
                CoverArtId = album.CoverArt,
                Year = album.Year,
                Genre = album.Genre,
                Genres = album.Genres.Length > 0
                    ? [.. album.Genres.Select(x => x.Name).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()]
                    : string.IsNullOrWhiteSpace(album.Genre) ? [] : [album.Genre],
                SongCount = album.SongCount,
                DurationSeconds = album.Duration,
                IsFavourite = album.Starred != null,
                Songs = [.. album.Song.OrderBy(x => x.DiscNumber).ThenBy(x => x.Track).Select(x => x.ToSongItem())]
            });
        }

        public async Task<GetArtistsDto> GetArtists()
        {
            var credentials = await currentUserHelper.GetCredentials();
            var artists = await navidromeClient.GetArtists(credentials);

            return new GetArtistsDto { Artists = [.. artists.OrderBy(x => x.Name).Select(x => x.ToArtistSummaryItem())] };
        }

        public async Task<Result<GetArtistDto>> GetArtist(string artistId)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var artist = await navidromeClient.GetArtist(credentials, artistId);

            if (artist == null)
            {
                return Result.NotFoundFail<GetArtistDto>("Artist not found");
            }

            // Subsonic has no "popular songs in my library", so rank the songs of the artist's first few albums by plays
            var albums = await Task.WhenAll(artist.Album.Take(4).Select(x => navidromeClient.GetAlbum(credentials, x.Id)));
            var popular = albums
                .OfType<NavidromeAlbum>()
                .SelectMany(x => x.Song)
                .OrderByDescending(x => x.PlayCount ?? 0)
                .ThenBy(x => x.Title)
                .Take(PopularSongCount);

            return Result.Ok(new GetArtistDto
            {
                Id = artist.Id,
                Name = artist.Name,
                CoverArtId = artist.CoverArt,
                AlbumCount = artist.AlbumCount,
                IsFavourite = artist.Starred != null,
                PopularSongs = [.. popular.Select(x => x.ToSongItem())],
                Albums = [.. artist.Album.Select(x => x.ToAlbumSummaryItem())]
            });
        }

        public async Task<GetLikedSongsDto> GetLikedSongs()
        {
            var credentials = await currentUserHelper.GetCredentials();
            var starred = await navidromeClient.GetStarred(credentials);

            return new GetLikedSongsDto { Songs = [.. starred.Song.Select(x => x.ToSongItem())] };
        }
    }
}
