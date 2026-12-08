using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Feedback.Requests;
using Rabbithole.Domain.DTOs.Feedback.Responses;
using Rabbithole.Domain.Interfaces.Api.Feedback;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class FeedbackController(IFeedbackService feedbackService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetBlockedDto>> GetBlocked()
        {
            return Ok(await feedbackService.GetBlocked());
        }

        [HttpPost]
        public async Task<ActionResult> BlockSong([FromBody] BlockSongRequest request)
        {
            var result = await feedbackService.BlockSong(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> BlockArtist([FromBody] BlockArtistRequest request)
        {
            var result = await feedbackService.BlockArtist(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> Unblock([FromBody] UnblockRequest request)
        {
            var result = await feedbackService.Unblock(request);
            return result.ToActionResult();
        }
    }
}
