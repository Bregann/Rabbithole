using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Interfaces.Api.Requests;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class SoulseekController(ISoulseekStatusService soulseekStatusService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetSoulseekStatusDto>> GetStatus()
        {
            return Ok(await soulseekStatusService.GetStatus());
        }

        [HttpPost]
        public async Task<ActionResult> Reconnect()
        {
            var result = await soulseekStatusService.Reconnect();
            return result.ToActionResult();
        }
    }
}
