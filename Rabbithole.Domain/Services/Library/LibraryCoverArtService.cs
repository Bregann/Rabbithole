using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Api.Library;
using Rabbithole.Domain.Interfaces.Api.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Library
{
    /// <summary>Navidrome's covers, and podcasts' and audiobooks' artwork (stored by Rabbithole), behind one endpoint</summary>
    public class LibraryCoverArtService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper, IPodcastMediaService podcastMediaService,
        IAudiobookMediaService audiobookMediaService) : ILibraryCoverArtService
    {
        // Covers are only ever shown at a few sizes; snapping to them keeps the browser cache effective
        private static readonly int[] _sizes = [64, 160, 300, 600];

        public async Task<Result<CoverArtResult>> GetCoverArt(string coverArtId, int size)
        {
            if (coverArtId.TryGetPodcastCoverId(out var podcastId))
            {
                return await podcastMediaService.GetPodcastImage(podcastId, size);
            }

            if (coverArtId.TryGetAudiobookCoverId(out var audiobookId))
            {
                return await audiobookMediaService.GetCover(audiobookId, size);
            }

            var credentials = await currentUserHelper.GetCredentials();
            var snappedSize = _sizes.FirstOrDefault(x => x >= size, _sizes[^1]);
            var cover = await navidromeClient.GetCoverArt(credentials, coverArtId, snappedSize);

            if (cover == null)
            {
                return Result.NotFoundFail<CoverArtResult>("Cover art not found");
            }

            return Result.Ok(new CoverArtResult { Content = cover.Content, ContentType = cover.ContentType });
        }
    }
}
