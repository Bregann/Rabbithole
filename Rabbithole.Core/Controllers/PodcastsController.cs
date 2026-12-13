using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Podcasts.Requests;
using Rabbithole.Domain.DTOs.Podcasts.Responses;
using Rabbithole.Domain.Interfaces.Api.Podcasts;

namespace Rabbithole.Core.Controllers
{
    /// <summary>Episodes stream and show their artwork through the Player and Library endpoints, like songs</summary>
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class PodcastsController(IPodcastBrowseService podcastBrowseService, IPodcastSearchService podcastSearchService, IPodcastSubscriptionService podcastSubscriptionService,
        IPodcastProgressService podcastProgressService, IPodcastRefreshService podcastRefreshService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetPodcastsDto>> GetPodcasts()
        {
            return Ok(await podcastBrowseService.GetPodcasts());
        }

        [HttpGet]
        public async Task<ActionResult<GetPodcastDto>> GetPodcast([FromQuery] int podcastId)
        {
            var result = await podcastBrowseService.GetPodcast(podcastId);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<SearchPodcastsDto>> SearchPodcasts([FromQuery] string query)
        {
            var result = await podcastSearchService.SearchPodcasts(query);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<OpenPodcastDto>> OpenPodcast([FromBody] OpenPodcastRequest request)
        {
            var result = await podcastSubscriptionService.OpenPodcast(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<SubscribePodcastDto>> Subscribe([FromBody] SubscribePodcastRequest request)
        {
            var result = await podcastSubscriptionService.Subscribe(request);
            return result.ToActionResult();
        }

        [HttpDelete]
        public async Task<ActionResult> Unsubscribe([FromBody] UnsubscribePodcastRequest request)
        {
            var result = await podcastSubscriptionService.Unsubscribe(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> RefreshPodcast([FromBody] RefreshPodcastRequest request)
        {
            var result = await podcastRefreshService.RefreshPodcast(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> SaveEpisodeProgress([FromBody] SaveEpisodeProgressRequest request)
        {
            var result = await podcastProgressService.SaveEpisodeProgress(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> SetEpisodePlayed([FromBody] SetEpisodePlayedRequest request)
        {
            var result = await podcastProgressService.SetEpisodePlayed(request);
            return result.ToActionResult();
        }
    }
}
