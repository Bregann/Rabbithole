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
    public class PlayerController(IPlayerStreamService playerStreamService, IPlayerScrobbleService playerScrobbleService, IPlayQueueService playQueueService) : ControllerBase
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

        [HttpPost]
        public async Task<ActionResult> Scrobble([FromBody] ScrobbleRequest request)
        {
            var result = await playerScrobbleService.Scrobble(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> RecordPlaylistPlay([FromBody] RecordPlaylistPlayRequest request)
        {
            var result = await playerScrobbleService.RecordPlaylistPlay(request);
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
    }
}
