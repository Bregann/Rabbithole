using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.ActionResults;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.Interfaces.Api.Discover;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class GraphController(IArtistGraphService artistGraphService, IArtistPreviewService artistPreviewService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetArtistGraphDto>> GetArtistGraph([FromQuery] string? artistName, [FromQuery] long? deezerArtistId)
        {
            var result = await artistGraphService.GetArtistGraph(artistName, deezerArtistId);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetArtistTopTracksDto>> GetTopTracks([FromQuery] long deezerArtistId)
        {
            var result = await artistPreviewService.GetTopTracks(deezerArtistId);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<IActionResult> GetPreview([FromQuery] long trackId)
        {
            var result = await artistPreviewService.GetPreview(trackId);

            if (!result.Success)
            {
                return result.ToErrorResponse();
            }

            // Deezer signs each preview link for a short while, so the app asks again every time it plays one
            return new ProxiedStreamResult(result.Value.Content, result.Value.ContentType) { ContentLength = result.Value.ContentLength, CacheControl = "no-store" };
        }
    }
}
