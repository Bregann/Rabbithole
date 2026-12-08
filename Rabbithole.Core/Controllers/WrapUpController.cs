using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.WrapUp.Requests;
using Rabbithole.Domain.DTOs.WrapUp.Responses;
using Rabbithole.Domain.Interfaces.Api.WrapUp;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class WrapUpController(IWrapUpService wrapUpService, IWrapUpPlaylistService wrapUpPlaylistService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetWrapUpYearsDto>> GetWrapUpYears([FromQuery] string? timeZone)
        {
            return Ok(await wrapUpService.GetWrapUpYears(timeZone));
        }

        [HttpGet]
        public async Task<ActionResult<GetWrapUpDto>> GetWrapUp([FromQuery] int year, [FromQuery] string? timeZone)
        {
            var result = await wrapUpService.GetWrapUp(year, timeZone);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<SaveWrapUpPlaylistDto>> SaveTopSongsPlaylist([FromBody] SaveWrapUpPlaylistRequest request)
        {
            var result = await wrapUpPlaylistService.SaveTopSongs(request);
            return result.ToActionResult();
        }
    }
}
