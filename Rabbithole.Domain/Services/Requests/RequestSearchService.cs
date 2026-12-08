using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// Looks the text up in MusicBrainz through Lidarr, then marks what the library already has (by normalised name) and
    /// what the household has already requested, so the app shows "In your library" or "Requested" instead of a button.
    /// </summary>
    public class RequestSearchService(
        AppDbContext context,
        ILidarrClient lidarrClient,
        INavidromeClient navidromeClient,
        ICurrentUserHelper currentUserHelper) : IRequestSearchService
    {
        private const int MaxArtists = 6;
        private const int MaxAlbums = 12;
        private const int LibraryAlbumCandidates = 40;

        public async Task<Result<SearchRequestablesDto>> Search(string query)
        {
            if (!lidarrClient.IsConfigured)
            {
                return Result.Fail<SearchRequestablesDto>("Requests aren't set up on this server");
            }

            var text = query.Trim();

            if (text.Length < 2)
            {
                return Result.Ok(new SearchRequestablesDto());
            }

            var credentials = await currentUserHelper.GetCredentials();
            var artistsTask = lidarrClient.LookupArtists(text);
            var albumsTask = lidarrClient.LookupAlbums(text);
            var libraryArtistsTask = navidromeClient.GetArtists(credentials);
            var librarySearchTask = navidromeClient.Search(credentials, text, 0, LibraryAlbumCandidates, 0);
            await Task.WhenAll(artistsTask, albumsTask, libraryArtistsTask, librarySearchTask);

            var artists = artistsTask.Result.Where(x => !string.IsNullOrEmpty(x.ForeignArtistId)).Take(MaxArtists).ToArray();
            var albums = albumsTask.Result.Where(x => !string.IsNullOrEmpty(x.ForeignAlbumId)).Take(MaxAlbums).ToArray();

            var libraryArtists = libraryArtistsTask.Result
                .GroupBy(x => x.Name.NormaliseArtistName())
                .ToDictionary(x => x.Key, x => x.First());

            var artistIds = artists.Select(x => x.ForeignArtistId).ToArray();
            var albumIds = albums.Select(x => x.ForeignAlbumId).ToArray();

            var artistRequests = await context.MusicRequests
                .Where(x => x.Kind == RequestKind.Artist && artistIds.Contains(x.ForeignArtistId))
                .Select(x => new { x.ForeignArtistId, x.Id })
                .ToArrayAsync();

            var albumRequests = await context.MusicRequests
                .Where(x => x.Kind == RequestKind.Album && x.ForeignAlbumId != null && albumIds.Contains(x.ForeignAlbumId))
                .Select(x => new { x.ForeignAlbumId, x.Id })
                .ToArrayAsync();

            return Result.Ok(new SearchRequestablesDto
            {
                Artists = [.. artists.Select(artist => new RequestableArtistItem
                {
                    ForeignArtistId = artist.ForeignArtistId,
                    Name = artist.ArtistName,
                    Disambiguation = string.IsNullOrWhiteSpace(artist.Disambiguation) ? null : artist.Disambiguation,
                    ArtistType = artist.ArtistType,
                    ImageUrl = artist.GetPictureUrl(),
                    LibraryArtist = libraryArtists.GetValueOrDefault(artist.ArtistName.NormaliseArtistName())?.ToArtistSummaryItem(),
                    RequestId = artistRequests.FirstOrDefault(x => x.ForeignArtistId == artist.ForeignArtistId)?.Id
                })],
                Albums = [.. albums.Select(album => new RequestableAlbumItem
                {
                    ForeignAlbumId = album.ForeignAlbumId,
                    Title = album.Title,
                    ArtistName = album.Artist?.ArtistName ?? "",
                    ForeignArtistId = album.Artist?.ForeignArtistId ?? "",
                    Year = album.ReleaseDate?.Year,
                    AlbumType = album.AlbumType,
                    CoverUrl = album.GetCoverUrl(),
                    LibraryAlbumId = FindLibraryAlbum(librarySearchTask.Result.Album, album)?.Id,
                    RequestId = albumRequests.FirstOrDefault(x => x.ForeignAlbumId == album.ForeignAlbumId)?.Id
                })]
            });
        }

        private static NavidromeAlbum? FindLibraryAlbum(NavidromeAlbum[] libraryAlbums, LidarrAlbum album)
        {
            var title = album.Title.NormaliseTitle();
            var artist = (album.Artist?.ArtistName ?? "").NormaliseArtistName();

            return libraryAlbums.FirstOrDefault(x => x.Name.NormaliseTitle() == title && (x.Artist ?? "").NormaliseArtistName() == artist);
        }
    }
}
