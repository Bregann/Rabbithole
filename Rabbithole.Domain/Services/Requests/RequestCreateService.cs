using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Requests;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Requests
{
    /// <summary>
    /// Adds requests to Lidarr. Lidarr only downloads whole albums, so a song is requested as its album. An album request
    /// adds a new artist monitoring nothing else; an artist request for someone new is their whole discography (every
    /// album Lidarr's metadata profile allows), and for an artist Lidarr has, the monitored albums still missing: it never
    /// monitors albums someone unmonitored in Lidarr. Every request counts once towards the requester's weekly limit.
    /// </summary>
    public class RequestCreateService(
        AppDbContext context,
        ILidarrClient lidarrClient,
        ILidarrAddDefaultsHelper lidarrAddDefaultsHelper,
        IRequestQuotaHelper requestQuotaHelper,
        ICurrentUserHelper currentUserHelper,
        TimeProvider timeProvider) : IRequestCreateService
    {
        private const string NotSetUp = "Requests aren't set up on this server";

        public async Task<Result<RequestAlbumDto>> RequestAlbum(RequestAlbumRequest request)
        {
            if (!lidarrClient.IsConfigured)
            {
                return Result.Fail<RequestAlbumDto>(NotSetUp);
            }

            if (await context.MusicRequests.AnyAsync(x => x.Kind == RequestKind.Album && x.ForeignAlbumId == request.ForeignAlbumId))
            {
                return Result.ConflictFail<RequestAlbumDto>("This album has already been requested");
            }

            var limitReached = await LimitReached();

            if (limitReached != null)
            {
                return Result.Fail<RequestAlbumDto>(limitReached);
            }

            var album = await lidarrClient.GetAlbumByForeignId(request.ForeignAlbumId);

            if (album != null)
            {
                if (album.IsComplete())
                {
                    return Result.ConflictFail<RequestAlbumDto>("Lidarr already has this album");
                }

                // Lidarr knows it (another album by an artist it has, or one only opened in requests) but isn't after it yet
                await EnsureArtistMonitored(album.ArtistId);
                await lidarrClient.SetAlbumsMonitored([album.Id], true);

                if (request.SearchAutomatically)
                {
                    await lidarrClient.SearchAlbums([album.Id]);
                }
            }
            else
            {
                var lookup = (await lidarrClient.LookupAlbums($"lidarr:{request.ForeignAlbumId}"))
                    .FirstOrDefault(x => string.Equals(x.ForeignAlbumId, request.ForeignAlbumId, StringComparison.OrdinalIgnoreCase));

                if (lookup?.Artist == null)
                {
                    return Result.NotFoundFail<RequestAlbumDto>("MusicBrainz doesn't know this album");
                }

                album = await lidarrClient.AddAlbum(await PrepareAlbum(lookup, request.SearchAutomatically));
            }

            var saved = await Save(new MusicRequest
            {
                UserId = currentUserHelper.UserId,
                Kind = RequestKind.Album,
                ArtistName = album.Artist?.ArtistName ?? "",
                AlbumTitle = album.Title,
                ForeignArtistId = album.Artist?.ForeignArtistId ?? "",
                ForeignAlbumId = album.ForeignAlbumId,
                LidarrArtistId = album.ArtistId,
                LidarrAlbumId = album.Id,
                CoverUrl = album.GetCoverUrl(),
                RequestedAt = timeProvider.GetUtcNow().UtcDateTime
            });

            Log.Information($"[Requests] User {saved.UserId} requested {saved.ArtistName} - {saved.AlbumTitle} ({(request.SearchAutomatically ? "automatic search" : "choosing a release")})");
            return Result.Ok(new RequestAlbumDto { RequestId = saved.Id });
        }

        public async Task<Result<RequestArtistDto>> RequestArtist(RequestArtistRequest request)
        {
            if (!lidarrClient.IsConfigured)
            {
                return Result.Fail<RequestArtistDto>(NotSetUp);
            }

            if (await context.MusicRequests.AnyAsync(x => x.Kind == RequestKind.Artist && x.ForeignArtistId == request.ForeignArtistId))
            {
                return Result.ConflictFail<RequestArtistDto>("This artist has already been requested");
            }

            var limitReached = await LimitReached();

            if (limitReached != null)
            {
                return Result.Fail<RequestArtistDto>(limitReached);
            }

            var existing = await lidarrClient.GetArtistByForeignId(request.ForeignArtistId);
            LidarrArtist artist;
            string? coverUrl;

            if (existing != null)
            {
                // Lidarr has them: look for the monitored albums that are missing. Unmonitored ones are left alone, as
                // they're often unmonitored on purpose (singles that repeat an album's tracks); they can be requested one by one
                var albums = await lidarrClient.GetArtistAlbums(existing.Id);
                var missing = albums.Where(x => !x.IsComplete()).ToArray();
                var wanted = missing.Where(x => x.Monitored).Select(x => x.Id).ToArray();

                if (missing.Length == 0)
                {
                    return Result.ConflictFail<RequestArtistDto>($"Lidarr already has everything by {existing.ArtistName}");
                }

                if (wanted.Length == 0)
                {
                    return Result.ConflictFail<RequestArtistDto>($"Everything missing by {existing.ArtistName} is unmonitored. Request the albums you want one by one");
                }

                if (!existing.Monitored)
                {
                    await lidarrClient.SetArtistMonitored(existing.Id, true, null);
                }

                await lidarrClient.SearchAlbums(wanted);
                artist = existing;
                coverUrl = existing.GetPictureUrl();
            }
            else
            {
                var lookup = (await lidarrClient.LookupArtists($"lidarr:{request.ForeignArtistId}"))
                    .FirstOrDefault(x => string.Equals(x.ForeignArtistId, request.ForeignArtistId, StringComparison.OrdinalIgnoreCase));

                if (lookup == null)
                {
                    return Result.NotFoundFail<RequestArtistDto>("MusicBrainz doesn't know this artist");
                }

                artist = await lidarrClient.AddArtist(await PrepareArtist(lookup, "all", searchForMissingAlbums: true));
                coverUrl = lookup.GetPictureUrl();
            }

            var saved = await Save(new MusicRequest
            {
                UserId = currentUserHelper.UserId,
                Kind = RequestKind.Artist,
                ArtistName = artist.ArtistName,
                ForeignArtistId = artist.ForeignArtistId,
                LidarrArtistId = artist.Id,
                CoverUrl = coverUrl,
                RequestedAt = timeProvider.GetUtcNow().UtcDateTime
            });

            Log.Information($"[Requests] User {saved.UserId} requested everything by {saved.ArtistName}");
            return Result.Ok(new RequestArtistDto { RequestId = saved.Id });
        }

        /// <summary>
        /// Artists opened in requests are added unmonitored, and Lidarr doesn't grab releases for those: requesting one of
        /// their albums monitors the artist, leaving their other albums and new releases as they were
        /// </summary>
        private async Task EnsureArtistMonitored(int artistId)
        {
            if (await lidarrClient.GetArtist(artistId) is { Monitored: false })
            {
                await lidarrClient.SetArtistMonitored(artistId, true, null);
            }
        }

        /// <summary>The error to show when this week's requests are used up, or null</summary>
        private async Task<string?> LimitReached()
        {
            var allowance = await requestQuotaHelper.GetAllowance(currentUserHelper.UserId);

            if (allowance.HasRequestsLeft)
            {
                return null;
            }

            var nextFree = allowance.NextFreeAt is { } date ? $" Another frees up on {date:ddd d MMM} at {date:HH:mm} UTC" : "";
            return $"You've used your {allowance.WeeklyLimit} requests for this week.{nextFree}";
        }

        /// <summary>The lookup's album, monitored, with its artist ready to be added monitoring nothing else</summary>
        private async Task<LidarrAlbum> PrepareAlbum(LidarrAlbum lookup, bool searchAutomatically)
        {
            lookup.Monitored = true;
            lookup.AddOptions = new LidarrAlbumAddOptions { SearchForNewAlbum = searchAutomatically };
            lookup.Artist = await PrepareArtist(lookup.Artist!, "none", searchForMissingAlbums: false);
            return lookup;
        }

        private async Task<LidarrArtist> PrepareArtist(LidarrArtist lookup, string monitor, bool searchForMissingAlbums)
        {
            var defaults = await lidarrAddDefaultsHelper.GetDefaults();

            lookup.QualityProfileId = defaults.QualityProfileId;
            lookup.MetadataProfileId = defaults.MetadataProfileId;
            lookup.RootFolderPath = defaults.RootFolderPath;
            lookup.Monitored = true;
            lookup.MonitorNewItems = "none";
            lookup.AddOptions = new LidarrArtistAddOptions { Monitor = monitor, Monitored = true, SearchForMissingAlbums = searchForMissingAlbums };
            return lookup;
        }

        private async Task<MusicRequest> Save(MusicRequest request)
        {
            context.MusicRequests.Add(request);
            await context.SaveChangesAsync();
            return request;
        }
    }
}
