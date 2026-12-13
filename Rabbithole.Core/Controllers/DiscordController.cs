using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.ActionResults;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Discord.Responses;
using Rabbithole.Domain.Interfaces.Api.Discord;

namespace Rabbithole.Core.Controllers
{
    /// <summary>Showing what's playing on Discord, from the desktop app</summary>
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class DiscordController(IDiscordPresenceService discordPresenceService, IDiscordCoverService discordCoverService) : ControllerBase
    {
        [HttpGet]
        public ActionResult<GetDiscordSettingsDto> GetDiscordSettings()
        {
            return Ok(discordPresenceService.GetDiscordSettings());
        }

        [HttpGet]
        public ActionResult<GetPresenceCoverDto> GetPresenceCover([FromQuery] string coverArtId)
        {
            var result = discordPresenceService.GetPresenceCover(coverArtId);
            return result.ToActionResult();
        }

        /// <summary>Discord fetching the cover it shows. The code stands in for sign-in and grants only this cover</summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> PresenceCoverArt([FromQuery] string code)
        {
            var result = await discordCoverService.GetPresenceCoverArt(code);

            if (!result.Success)
            {
                return result.ToErrorResponse();
            }

            return new ProxiedStreamResult(result.Value.Content, result.Value.ContentType) { CacheControl = "public, max-age=86400" };
        }
    }
}
