using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Requests;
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
    /// The interactive search: Lidarr asks every indexer for the album, Rabbithole scores what comes back and the user picks
    /// one, which Lidarr then downloads. Lidarr only keeps the results for 30 minutes.
    /// </summary>
    public class ReleaseSearchService(
        AppDbContext context,
        ILidarrClient lidarrClient,
        IReleaseScoringHelper releaseScoringHelper,
        ISoulseekStatusService soulseekStatusService,
        ICurrentUserHelper currentUserHelper) : IReleaseSearchService
    {
        private const string NotSetUp = "Requests aren't set up on this server";
        private const string RequestNotFound = "Request not found";
        private const string AlbumsOnly = "Releases can only be chosen for an album request";

        public async Task<Result<GetReleasesDto>> GetReleases(int requestId)
        {
            if (!lidarrClient.IsConfigured)
            {
                return Result.Fail<GetReleasesDto>(NotSetUp);
            }

            var request = await FindRequest(requestId);

            if (request == null)
            {
                return Result.NotFoundFail<GetReleasesDto>(RequestNotFound);
            }

            if (request.Kind != RequestKind.Album || request.LidarrAlbumId is not { } albumId)
            {
                return Result.Fail<GetReleasesDto>(AlbumsOnly);
            }

            var album = (await lidarrClient.GetAlbums([albumId])).FirstOrDefault();

            if (album == null)
            {
                return Result.NotFoundFail<GetReleasesDto>("Lidarr no longer has this album");
            }

            var releasesTask = lidarrClient.GetReleases(albumId);
            var soulseekTask = soulseekStatusService.GetStatus();
            await Task.WhenAll(releasesTask, soulseekTask);

            var soulseek = soulseekTask.Result.State;
            var expectation = new ReleaseExpectation
            {
                TrackCount = album.GetExpectedTrackCount(),
                DurationSeconds = album.Duration > 0 ? (int)Math.Round(album.Duration / 1000.0) : null
            };

            // Without slskd set up Rabbithole can't tell, so Soulseek results are offered as normal
            var soulseekAvailable = soulseek is SoulseekState.Connected or SoulseekState.Connecting or SoulseekState.NotConfigured;
            var ranked = releaseScoringHelper.Rank(releasesTask.Result, expectation, soulseekAvailable);

            return Result.Ok(new GetReleasesDto
            {
                RequestId = requestId,
                ArtistName = request.ArtistName,
                AlbumTitle = request.AlbumTitle ?? album.Title,
                CoverUrl = request.CoverUrl ?? album.GetCoverUrl(),
                ExpectedTrackCount = expectation.TrackCount,
                DurationSeconds = expectation.DurationSeconds,
                Soulseek = soulseek,
                Releases = [.. ranked.Select(x => new ReleaseItem
                {
                    Guid = x.Release.Guid,
                    IndexerId = x.Release.IndexerId,
                    Indexer = x.Release.Indexer ?? "",
                    Protocol = x.Protocol,
                    Title = x.Release.Title,
                    SizeBytes = x.Release.Size,
                    TrackCount = x.TrackCount,
                    Kbps = x.Kbps,
                    Quality = x.Release.Quality?.Quality?.Name ?? "Unknown",
                    Seeders = x.Release.Seeders,
                    Leechers = x.Release.Leechers,
                    Rejections = x.Release.Rejections,
                    AgeHours = Math.Round(x.Release.AgeHours, 1),
                    SizeVerdict = x.SizeVerdict,
                    IsUnavailable = x.IsUnavailable,
                    IsRecommended = x.IsRecommended
                })]
            });
        }

        public async Task<Result> GrabRelease(GrabReleaseRequest request)
        {
            if (!lidarrClient.IsConfigured)
            {
                return Result.Fail(NotSetUp);
            }

            var found = await FindRequest(request.RequestId);

            if (found == null)
            {
                return Result.NotFoundFail(RequestNotFound);
            }

            if (found.Kind != RequestKind.Album || found.LidarrAlbumId == null)
            {
                return Result.Fail(AlbumsOnly);
            }

            if (!await lidarrClient.GrabRelease(request.Guid, request.IndexerId))
            {
                return Result.NotFoundFail("That search has expired. Search again and pick a release");
            }

            Log.Information($"[Requests] User {currentUserHelper.UserId} grabbed a release for {found.ArtistName} - {found.AlbumTitle}");
            return Result.Ok();
        }

        /// <summary>The signed-in user's request; other people's can't be searched or grabbed for</summary>
        private Task<MusicRequest?> FindRequest(int requestId)
        {
            var userId = currentUserHelper.UserId;
            return context.MusicRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == requestId && x.UserId == userId);
        }
    }
}
