using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// An artist's page in requests, like Lidarr's own: their albums with what's on disk, the library's copies and the
    /// household's requests. Lidarr only lists the albums of artists it has, so opening one it doesn't have adds them,
    /// unmonitored and without a search, so nothing downloads until someone asks. Nothing here removes or unmonitors anything.
    /// </summary>
    public class RequestArtistService(
        AppDbContext context,
        ILidarrClient lidarrClient,
        ILidarrAddDefaultsHelper lidarrAddDefaultsHelper,
        INavidromeClient navidromeClient,
        ICurrentUserHelper currentUserHelper,
        TimeProvider timeProvider) : IRequestArtistService
    {
        private const string NotSetUp = "Requests aren't set up on this server";

        /// <summary>How long after adding an artist an empty discography means Lidarr is still fetching it</summary>
        private static readonly TimeSpan _refreshWindow = TimeSpan.FromMinutes(2);

        public async Task<Result<GetRequestArtistDto>> GetArtist(string foreignArtistId)
        {
            if (!lidarrClient.IsConfigured)
            {
                return Result.Fail<GetRequestArtistDto>(NotSetUp);
            }

            var artist = await lidarrClient.GetArtistByForeignId(foreignArtistId) ?? await AddUnmonitored(foreignArtistId);

            if (artist == null)
            {
                return Result.NotFoundFail<GetRequestArtistDto>("MusicBrainz doesn't know this artist");
            }

            var albumsTask = lidarrClient.GetArtistAlbums(artist.Id);
            var queueTask = lidarrClient.GetQueue();
            var libraryTask = FindLibraryArtist(artist.ArtistName);
            await Task.WhenAll(albumsTask, queueTask, libraryTask);

            var albums = albumsTask.Result;
            var queue = queueTask.Result;
            var libraryArtist = libraryTask.Result;
            var libraryAlbums = (libraryArtist?.Album ?? [])
                .GroupBy(x => x.Name.NormaliseTitle())
                .ToDictionary(x => x.Key, x => x.First().Id);

            var userId = currentUserHelper.UserId;
            var requests = await context.MusicRequests
                .Where(x => x.ForeignArtistId == artist.ForeignArtistId)
                .Select(x => new { x.Id, x.Kind, x.ForeignAlbumId, x.UserId })
                .ToArrayAsync();

            var isAdmin = await context.Users.Where(x => x.Id == userId).Select(x => x.IsAdmin).FirstOrDefaultAsync();
            var added = artist.Added;
            var refreshing = albums.Length == 0 && added != null && timeProvider.GetUtcNow().UtcDateTime - added.Value.ToUniversalTime() < _refreshWindow;

            return Result.Ok(new GetRequestArtistDto
            {
                ForeignArtistId = artist.ForeignArtistId,
                Name = artist.ArtistName,
                Disambiguation = string.IsNullOrWhiteSpace(artist.Disambiguation) ? null : artist.Disambiguation,
                ArtistType = artist.ArtistType,
                Status = artist.Status,
                Overview = string.IsNullOrWhiteSpace(artist.Overview) ? null : artist.Overview.Trim(),
                Genres = artist.Genres,
                ImageUrl = artist.GetPictureUrl(),
                FanartUrl = artist.GetFanartUrl(),
                Monitored = artist.Monitored,
                MonitoringNewReleases = artist.Monitored && artist.MonitorNewItems == "all",
                LibraryArtistId = libraryArtist?.Id,
                LidarrUrl = isAdmin ? lidarrClient.GetArtistPageUrl(artist.ForeignArtistId) : null,
                RequestId = requests.FirstOrDefault(x => x.Kind == RequestKind.Artist && x.UserId == userId)?.Id,
                Refreshing = refreshing,
                Albums = [.. albums
                    .OrderByDescending(x => x.ReleaseDate ?? DateTime.MinValue)
                    .Select(album =>
                    {
                        var albumRequests = requests.Where(x => x.Kind == RequestKind.Album && x.ForeignAlbumId == album.ForeignAlbumId).ToArray();
                        var queued = queue.Where(x => x.AlbumId == album.Id).ToArray();

                        return new RequestArtistAlbumItem
                        {
                            ForeignAlbumId = album.ForeignAlbumId,
                            Title = album.Title,
                            AlbumType = string.IsNullOrWhiteSpace(album.AlbumType) ? "Other" : album.AlbumType,
                            SecondaryTypes = album.SecondaryTypes,
                            ReleaseDate = album.ReleaseDate,
                            CoverUrl = album.GetCoverUrl(),
                            TrackFileCount = album.Statistics?.TrackFileCount ?? 0,
                            TrackCount = album.GetExpectedTrackCount() ?? album.Statistics?.TotalTrackCount ?? 0,
                            State = GetState(album, queued),
                            Progress = album.IsComplete() ? null : GetProgress(queued),
                            Monitored = album.Monitored,
                            LibraryAlbumId = libraryAlbums.GetValueOrDefault(album.Title.NormaliseTitle()),
                            RequestId = albumRequests.FirstOrDefault(x => x.UserId == userId)?.Id,
                            RequestedBySomeoneElse = albumRequests.Any(x => x.UserId != userId)
                        };
                    })]
            });
        }

        public async Task<Result> MonitorArtist(MonitorArtistRequest request)
        {
            if (!lidarrClient.IsConfigured)
            {
                return Result.Fail(NotSetUp);
            }

            var artist = await lidarrClient.GetArtistByForeignId(request.ForeignArtistId);

            if (artist == null)
            {
                return Result.NotFoundFail("Lidarr doesn't have this artist");
            }

            if (artist.Monitored && artist.MonitorNewItems == "all")
            {
                return Result.Ok();
            }

            await lidarrClient.SetArtistMonitored(artist.Id, true, "all");
            Log.Information($"[Requests] User {currentUserHelper.UserId} is monitoring {artist.ArtistName} for new releases");
            return Result.Ok();
        }

        /// <summary>Adds the artist so Lidarr lists their albums, monitoring nothing and searching for nothing</summary>
        private async Task<LidarrArtist?> AddUnmonitored(string foreignArtistId)
        {
            var lookup = (await lidarrClient.LookupArtists($"lidarr:{foreignArtistId}"))
                .FirstOrDefault(x => string.Equals(x.ForeignArtistId, foreignArtistId, StringComparison.OrdinalIgnoreCase));

            if (lookup == null)
            {
                return null;
            }

            var defaults = await lidarrAddDefaultsHelper.GetDefaults();
            lookup.QualityProfileId = defaults.QualityProfileId;
            lookup.MetadataProfileId = defaults.MetadataProfileId;
            lookup.RootFolderPath = defaults.RootFolderPath;
            lookup.Monitored = false;
            lookup.MonitorNewItems = "none";
            lookup.AddOptions = new LidarrArtistAddOptions { Monitor = "none", Monitored = false, SearchForMissingAlbums = false };

            var added = await lidarrClient.AddArtist(lookup);
            Log.Information($"[Requests] Added {added.ArtistName} to Lidarr, unmonitored, so their albums can be listed");
            return added;
        }

        /// <summary>The library's artist with this name, with their albums, or null</summary>
        private async Task<NavidromeArtist?> FindLibraryArtist(string name)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var normalised = name.NormaliseArtistName();
            var match = (await navidromeClient.GetArtists(credentials)).FirstOrDefault(x => x.Name.NormaliseArtistName() == normalised);

            return match == null ? null : await navidromeClient.GetArtist(credentials, match.Id);
        }

        private static RequestableAlbumState GetState(LidarrAlbum album, LidarrQueueRecord[] queued)
        {
            if (album.IsComplete())
            {
                return RequestableAlbumState.Complete;
            }

            if (queued.Length > 0)
            {
                return RequestableAlbumState.Downloading;
            }

            return album.Statistics?.TrackFileCount > 0 ? RequestableAlbumState.Partial : RequestableAlbumState.Missing;
        }

        private static double? GetProgress(LidarrQueueRecord[] queued)
        {
            var size = queued.Sum(x => x.Size);
            return size > 0 ? (double)((size - queued.Sum(x => x.Sizeleft)) / size) : null;
        }
    }
}
