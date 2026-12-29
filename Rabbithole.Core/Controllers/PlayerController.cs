using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.ActionResults;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.DTOs.Player.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Player;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class PlayerController(IPlayerStreamService playerStreamService, IPlayerScrobbleService playerScrobbleService, IRecentPlaysService recentPlaysService,
        IPlayQueueService playQueueService, IPlayerCastLinkService playerCastLinkService, IPlayerCastStreamService playerCastStreamService,
        ISongLevelsService songLevelsService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> Stream([FromQuery] string songId, [FromQuery] StreamQuality quality = StreamQuality.Original)
        {
            var result = await playerStreamService.Stream(songId, quality, Request.Headers.Range.FirstOrDefault());

            if (!result.Success)
            {
                return result.ToErrorResponse();
            }

            var stream = result.Value;
            return new ProxiedStreamResult(stream.Content, stream.ContentType)
            {
                ContentLength = stream.ContentLength,
                ContentRange = stream.ContentRange,
                IsPartial = stream.IsPartial,
                AcceptsRanges = stream.AcceptsRanges,
                CacheControl = "private, max-age=86400"
            };
        }

        /// <summary>Signed links to the given songs that a speaker (Chromecast, DLNA, Sonos) can play with no sign-in</summary>
        [HttpPost]
        public ActionResult<GetCastLinksDto> GetCastLinks([FromBody] GetCastLinksRequest request)
        {
            var result = playerCastLinkService.GetCastLinks(request);
            return result.ToActionResult();
        }

        /// <summary>A speaker playing a cast link. The token stands in for sign-in and grants only this song</summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> CastStream([FromQuery] string token)
        {
            var result = await playerCastStreamService.CastStream(token, Request.Headers.Range.FirstOrDefault());

            if (!result.Success)
            {
                return result.ToErrorResponse();
            }

            var stream = result.Value;
            return new ProxiedStreamResult(stream.Content, stream.ContentType)
            {
                ContentLength = stream.ContentLength,
                ContentRange = stream.ContentRange,
                IsPartial = stream.IsPartial,
                AcceptsRanges = stream.AcceptsRanges,
                CacheControl = "private, max-age=86400"
            };
        }

        /// <summary>A speaker showing a cast song's cover</summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> CastCoverArt([FromQuery] string token)
        {
            var result = await playerCastStreamService.CastCoverArt(token);

            if (!result.Success)
            {
                return result.ToErrorResponse();
            }

            return new ProxiedStreamResult(result.Value.Content, result.Value.ContentType) { CacheControl = "private, max-age=86400" };
        }

        [HttpPost]
        public async Task<ActionResult> Scrobble([FromBody] ScrobbleRequest request)
        {
            var result = await playerScrobbleService.Scrobble(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> RecordPlay([FromBody] RecordPlayRequest request)
        {
            var result = await recentPlaysService.RecordPlay(request);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetPlayQueueDto>> GetPlayQueue()
        {
            return Ok(await playQueueService.GetPlayQueue());
        }

        [HttpPost]
        public async Task<ActionResult> SavePlayQueue([FromBody] SavePlayQueueRequest request)
        {
            var result = await playQueueService.SavePlayQueue(request);
            return result.ToActionResult();
        }

        /// <summary>How loud the given songs are, for volume levelling. A song that isn't known yet is left out: ask again in a while</summary>
        [HttpPost]
        public async Task<ActionResult<GetSongLevelsDto>> GetSongLevels([FromBody] GetSongLevelsRequest request)
        {
            var result = await songLevelsService.GetSongLevels(request);
            return result.ToActionResult();
        }
    }
}
