using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.DTOs.Audiobooks.Responses;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;

namespace Rabbithole.Core.Controllers
{
    /// <summary>Parts stream and covers show through the Player and Library endpoints, like songs</summary>
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class AudiobooksController(IAudiobookBrowseService audiobookBrowseService, IAudiobookProgressService audiobookProgressService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetAudiobooksDto>> GetAudiobooks()
        {
            return Ok(await audiobookBrowseService.GetAudiobooks());
        }

        [HttpGet]
        public async Task<ActionResult<GetAudiobookDto>> GetAudiobook([FromQuery] int audiobookId)
        {
            var result = await audiobookBrowseService.GetAudiobook(audiobookId);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> SaveProgress([FromBody] SaveAudiobookProgressRequest request)
        {
            var result = await audiobookProgressService.SaveProgress(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> SetFinished([FromBody] SetAudiobookFinishedRequest request)
        {
            var result = await audiobookProgressService.SetFinished(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public ActionResult ScanLibrary()
        {
            var result = audiobookBrowseService.RequestScan();
            return result.ToActionResult();
        }
    }
}
