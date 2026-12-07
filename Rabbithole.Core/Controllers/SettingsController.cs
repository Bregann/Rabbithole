using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Settings.Requests;
using Rabbithole.Domain.DTOs.Settings.Responses;
using Rabbithole.Domain.Interfaces.Api.Settings;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class SettingsController(IAccountSettingsService accountSettingsService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetAccountSettingsDto>> GetAccountSettings()
        {
            return Ok(await accountSettingsService.GetAccountSettings());
        }

        [HttpPost]
        public async Task<ActionResult> UpdateListenBrainzUsername([FromBody] UpdateListenBrainzUsernameRequest request)
        {
            var result = await accountSettingsService.UpdateListenBrainzUsername(request);
            return result.ToActionResult();
        }
    }
}
