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
    public class RequestsController(
        IRequestSearchService requestSearchService,
        IRequestListService requestListService,
        IRequestCreateService requestCreateService,
        IReleaseSearchService releaseSearchService,
        IYouTubeRequestService youTubeRequestService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetRequestsDto>> GetRequests()
        {
            return Ok(await requestListService.GetRequests());
        }

        [HttpGet]
        public async Task<ActionResult<SearchRequestablesDto>> Search([FromQuery] string query)
        {
            var result = await requestSearchService.Search(query);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<SearchSongAlbumDto>> SearchSongAlbum([FromQuery] string artistName, [FromQuery] string songTitle, [FromQuery] string? albumTitle)
        {
            var result = await requestSearchService.SearchSongAlbum(artistName, songTitle, albumTitle);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<RequestAlbumDto>> RequestAlbum([FromBody] RequestAlbumRequest request)
        {
            var result = await requestCreateService.RequestAlbum(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<RequestArtistDto>> RequestArtist([FromBody] RequestArtistRequest request)
        {
            var result = await requestCreateService.RequestArtist(request);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetReleasesDto>> GetReleases([FromQuery] int requestId)
        {
            var result = await releaseSearchService.GetReleases(requestId);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> GrabRelease([FromBody] GrabReleaseRequest request)
        {
            var result = await releaseSearchService.GrabRelease(request);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetYouTubeDownloadsDto>> GetYouTubeDownloads()
        {
            return Ok(await youTubeRequestService.GetDownloads());
        }

        [HttpGet]
        public async Task<ActionResult<GetYouTubeInfoDto>> GetYouTubeInfo([FromQuery] string url)
        {
            var result = await youTubeRequestService.GetInfo(url);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<DownloadYouTubeDto>> DownloadYouTube([FromBody] DownloadYouTubeRequest request)
        {
            var result = await youTubeRequestService.Download(request);
            return result.ToActionResult();
        }
    }
}
