using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Stations.Requests;
using Rabbithole.Domain.DTOs.Stations.Responses;
using Rabbithole.Domain.Interfaces.Api.Stations;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class StationsController(IStationsService stationsService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetStationDto>> GetStation([FromQuery] GetStationRequest request)
        {
            var result = await stationsService.GetStation(request);
            return result.ToActionResult();
        }
    }
}
