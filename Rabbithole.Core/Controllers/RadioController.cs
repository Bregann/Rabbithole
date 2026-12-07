using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Radio.Responses;
using Rabbithole.Domain.Interfaces.Api.Radio;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class RadioController(IRadioService radioService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetRadioDto>> GetSongRadio([FromQuery] string songId)
        {
            var result = await radioService.GetSongRadio(songId);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetRadioDto>> GetAlbumRadio([FromQuery] string albumId)
        {
            var result = await radioService.GetAlbumRadio(albumId);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetRadioDto>> GetArtistRadio([FromQuery] string artistId)
        {
            var result = await radioService.GetArtistRadio(artistId);
            return result.ToActionResult();
        }
    }
}
