using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Audiobooks.Requests;
using Rabbithole.Domain.DTOs.Audiobooks.Responses;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Services.Audiobooks;

namespace Rabbithole.Core.Controllers
{
    /// <summary>Start an upload, send each file in chunks, then complete it to have it checked and added to the library</summary>
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class AudiobookUploadsController(IAudiobookUploadService audiobookUploadService, IAudiobookUploadCompleteService audiobookUploadCompleteService) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<StartAudiobookUploadDto>> StartUpload([FromBody] StartAudiobookUploadRequest request)
        {
            var result = await audiobookUploadService.StartUpload(request);
            return result.ToActionResult();
        }

        /// <summary>The chunk is the raw request body (application/octet-stream)</summary>
        [HttpPut]
        [RequestSizeLimit(AudiobookUploadService.ChunkSizeBytes + 65536)]
        public async Task<ActionResult<UploadAudiobookChunkDto>> UploadChunk([FromQuery] UploadAudiobookChunkRequest request)
        {
            var result = await audiobookUploadService.UploadChunk(request, Request.Body);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetAudiobookUploadDto>> GetUpload([FromQuery] Guid uploadId)
        {
            var result = await audiobookUploadService.GetUpload(uploadId);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<CompleteAudiobookUploadDto>> CompleteUpload([FromBody] CompleteAudiobookUploadRequest request)
        {
            var result = await audiobookUploadCompleteService.CompleteUpload(request);
            return result.ToActionResult();
        }

        [HttpDelete]
        public async Task<ActionResult> CancelUpload([FromBody] CancelAudiobookUploadRequest request)
        {
            var result = await audiobookUploadService.CancelUpload(request);
            return result.ToActionResult();
        }
    }
}
