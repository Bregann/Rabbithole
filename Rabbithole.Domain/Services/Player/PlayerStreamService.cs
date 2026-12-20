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
    /// <summary>
    /// Proxies Navidrome's stream so the clients never talk to Navidrome directly. The Range header is passed
    /// through so seeking works, and the URL is stable per song and quality so cached copies are recognised. Podcast
    /// episodes, audiobooks and a station host's clips play through here too, from their host, the audiobooks folder or the
    /// database (they aren't transcoded, so the quality doesn't apply).
    /// </summary>
    public class PlayerStreamService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper, IPodcastMediaService podcastMediaService,
        IAudiobookMediaService audiobookMediaService, IStationClipMediaService stationClipMediaService) : IPlayerStreamService
    {
        public async Task<Result<StreamResult>> Stream(string songId, StreamQuality quality, string? range)
        {
            if (songId.TryGetEpisodeId(out var episodeId))
            {
                return await podcastMediaService.StreamEpisode(episodeId, range);
            }

            if (songId.TryGetAudiobookPartId(out var audiobookFileId))
            {
                return await audiobookMediaService.StreamPart(audiobookFileId, range);
            }

            if (songId.TryGetHostClipId(out var stationClipId))
            {
                return await stationClipMediaService.StreamClip(stationClipId, range);
            }

            var credentials = await currentUserHelper.GetCredentials();
            var stream = await navidromeClient.Stream(credentials, songId, quality.ToMaxBitRate(), quality.ToTranscodeFormat(), range);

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
    }
}
