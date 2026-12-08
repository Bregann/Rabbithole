using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// Looks the text up in MusicBrainz through Lidarr, then marks what the library already has (by normalised name) and
    /// what the household has already requested, so the app shows "In your library" or "Requested" instead of a button.
    /// </summary>
    public partial class RequestSearchService(
        AppDbContext context,
        ILidarrClient lidarrClient,
        INavidromeClient navidromeClient,
        IDeezerClient deezerClient,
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
                    Genres = artist.Genres,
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

        public async Task<Result<SearchSongAlbumDto>> SearchSongAlbum(string artistName, string songTitle, string? albumTitle)
        {
            var album = string.IsNullOrWhiteSpace(albumTitle) ? await FindAlbumOnDeezer(artistName, songTitle) : albumTitle.Trim();

            // Without "(Deluxe Edition)" and the like, which MusicBrainz names differently or not at all
            var baseTitle = album == null ? null : BaseTitle(album);
            var query = string.IsNullOrEmpty(baseTitle) ? artistName.Trim() : $"{artistName.Trim()} {baseTitle}";
            var search = await Search(query);

            if (!search.Success)
            {
                return Result.Fail<SearchSongAlbumDto>(search.Error);
            }

            var results = search.Value;

            if (!string.IsNullOrEmpty(baseTitle))
            {
                var wanted = baseTitle.NormaliseTitle();
                results.Albums = [.. results.Albums.OrderBy(x => BaseTitle(x.Title).NormaliseTitle() == wanted ? 0 : 1)];
            }

            return Result.Ok(new SearchSongAlbumDto { AlbumTitle = album, Query = query, Results = results });
        }

        /// <summary>The song's album on Deezer, or null when Deezer isn't set up, can't be reached or doesn't have it</summary>
        private async Task<string?> FindAlbumOnDeezer(string artistName, string songTitle)
        {
            if (!deezerClient.IsConfigured)
            {
                return null;
            }

            try
            {
                var tracks = await deezerClient.SearchTracks(artistName, songTitle, 5);
                var artist = artistName.NormaliseArtistName();
                var title = songTitle.NormaliseTitle();
                var match = tracks.FirstOrDefault(x => (x.Artist?.Name ?? "").NormaliseArtistName() == artist && x.Title.NormaliseTitle() == title)
                    ?? tracks.FirstOrDefault(x => (x.Artist?.Name ?? "").NormaliseArtistName() == artist);

                return string.IsNullOrWhiteSpace(match?.Album?.Title) ? null : match.Album.Title;
            }
            catch (ExternalServiceException ex)
            {
                // The album is only a head start: without it the search falls back to the artist
                Log.Warning($"[Requests] Couldn't look up the album for {artistName} - {songTitle} on Deezer: {ex.Message}");
                return null;
            }
        }

        private static string BaseTitle(string title) => BracketedSuffix().Replace(title, "").Trim();

        [GeneratedRegex(@"\s*[\(\[][^\)\]]*[\)\]]")]
        private static partial Regex BracketedSuffix();

        private static NavidromeAlbum? FindLibraryAlbum(NavidromeAlbum[] libraryAlbums, LidarrAlbum album)
        {
            var title = album.Title.NormaliseTitle();
            var artist = (album.Artist?.ArtistName ?? "").NormaliseArtistName();

            return libraryAlbums.FirstOrDefault(x => x.Name.NormaliseTitle() == title && (x.Artist ?? "").NormaliseArtistName() == artist);
        }
    }
}
