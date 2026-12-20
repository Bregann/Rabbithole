using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Player
{
    public class PlayerCastStreamService(ICastLinkProtector castLinkProtector, IUserCredentialsHelper userCredentialsHelper, INavidromeClient navidromeClient,
        IPodcastMediaService podcastMediaService, IAudiobookMediaService audiobookMediaService, IStationClipMediaService stationClipMediaService) : IPlayerCastStreamService
    {
        private const string ExpiredError = "This cast link has expired";

        /// <summary>Speakers show the cover large, so send the biggest size the app uses</summary>
        private const int CoverArtSize = 600;

        public async Task<Result<StreamResult>> CastStream(string token, string? range)
        {
            var (link, credentials) = await OpenLink(token, CastLinkKind.Stream);

            if (link == null || credentials == null)
            {
                return Result.UnauthorizedFail<StreamResult>(ExpiredError);
            }

            if (link.Id.TryGetEpisodeId(out var episodeId))
            {
                return await podcastMediaService.StreamEpisode(episodeId, range);
            }

            if (link.Id.TryGetAudiobookPartId(out var audiobookFileId))
            {
                return await audiobookMediaService.StreamPart(audiobookFileId, range);
            }

            if (link.Id.TryGetHostClipId(out var stationClipId))
            {
                return await stationClipMediaService.StreamClip(stationClipId, range);
            }

            var stream = await navidromeClient.Stream(credentials, link.Id, link.Quality.ToMaxBitRate(), link.Quality.ToTranscodeFormat(), range);

            if (stream == null)
            {
                return Result.NotFoundFail<StreamResult>("Song not found");
            }

            return Result.Ok(new StreamResult
            {
                Content = stream.Content,
                ContentType = stream.ContentType,
                ContentLength = stream.ContentLength,
                ContentRange = stream.ContentRange,
                IsPartial = stream.IsPartial,
                AcceptsRanges = stream.AcceptsRanges
            });
        }

        public async Task<Result<CoverArtResult>> CastCoverArt(string token)
        {
            var (link, credentials) = await OpenLink(token, CastLinkKind.CoverArt);

            if (link == null || credentials == null)
            {
                return Result.UnauthorizedFail<CoverArtResult>(ExpiredError);
            }

            if (link.Id.TryGetPodcastCoverId(out var podcastId))
            {
                return await podcastMediaService.GetPodcastImage(podcastId, CoverArtSize);
            }

            if (link.Id.TryGetAudiobookCoverId(out var audiobookId))
            {
                return await audiobookMediaService.GetCover(audiobookId, CoverArtSize);
            }

            var cover = await navidromeClient.GetCoverArt(credentials, link.Id, CoverArtSize);

            if (cover == null)
            {
                return Result.NotFoundFail<CoverArtResult>("Cover art not found");
            }

            return Result.Ok(new CoverArtResult { Content = cover.Content, ContentType = cover.ContentType });
        }

        /// <summary>The link and its user's credentials; nulls when the token is bad, expired, the wrong kind, or the user is gone</summary>
        private async Task<(CastLink? Link, NavidromeCredentials? Credentials)> OpenLink(string token, CastLinkKind kind)
        {
            var link = castLinkProtector.Unprotect(token);

            if (link == null || link.Kind != kind)
            {
                return (null, null);
            }

            return (link, await userCredentialsHelper.GetCredentials(link.UserId));
        }
    }
}
