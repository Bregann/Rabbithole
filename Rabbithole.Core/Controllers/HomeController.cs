using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Domain.DTOs.Home.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Home;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class HomeController(IHomeService homeService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetHomeDto>> GetHome()
        {
            return Ok(await homeService.GetHome());
        }

        [HttpGet]
        public async Task<ActionResult<GetShuffleDto>> GetShuffle([FromQuery] ShuffleSource source)
        {
            return Ok(await homeService.GetShuffle(source));
        }
    }
}
