using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.Interfaces.Api.Discover;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class DiscoverController(IDiscoverService discoverService, IMadeForYouService madeForYouService, IDiscoverFeaturesService discoverFeaturesService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetDiscoverDto>> GetDiscover()
        {
            return Ok(await discoverService.GetDiscover());
        }

        [HttpGet]
        public ActionResult<GetDiscoverFeaturesDto> GetFeatures()
        {
            return Ok(discoverFeaturesService.GetFeatures());
        }

        [HttpGet]
        public async Task<ActionResult<GetMadeForYouPlaylistDto>> GetMadeForYouPlaylist([FromQuery] string playlistId)
        {
            var result = await madeForYouService.GetMadeForYouPlaylist(playlistId);
            return result.ToActionResult();
        }
    }
}
