using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Requests.Requests;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Interfaces.Api.Requests;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class RequestArtistsController(IRequestArtistService requestArtistService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetRequestArtistDto>> GetArtist([FromQuery] string foreignArtistId)
        {
            var result = await requestArtistService.GetArtist(foreignArtistId);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> MonitorArtist([FromBody] MonitorArtistRequest request)
        {
            var result = await requestArtistService.MonitorArtist(request);
            return result.ToActionResult();
        }
    }
}
