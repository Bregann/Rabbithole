using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Lyrics.Responses;
using Rabbithole.Domain.Interfaces.Api.Lyrics;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class LyricsController(ILyricsService lyricsService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetLyricsDto>> GetLyrics([FromQuery] string songId)
        {
            var result = await lyricsService.GetLyrics(songId);
            return result.ToActionResult();
        }
    }
}
