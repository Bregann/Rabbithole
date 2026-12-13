using Microsoft.Extensions.Caching.Memory;
using Rabbithole.Domain.DTOs.Discover;
using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.Interfaces.Api.Discover;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Discover
{
    /// <summary>
    /// Top tracks and their 30-second previews from Deezer. The track list is kept for a few hours; the preview audio is
    /// fetched fresh every time, because Deezer's preview links are signed and expire.
    /// </summary>
    public class ArtistPreviewService(IDeezerClient deezerClient, IMemoryCache memoryCache) : IArtistPreviewService
    {
        private const int TopTrackCount = 8;
        private const string NotSetUp = "The artist graph isn't set up on this server";

        private static readonly TimeSpan _cacheFor = TimeSpan.FromHours(6);

        public async Task<Result<GetArtistTopTracksDto>> GetTopTracks(long deezerArtistId)
        {
            if (!deezerClient.IsConfigured)
            {
                return Result.Fail<GetArtistTopTracksDto>(NotSetUp);
            }

            var tracks = await memoryCache.GetOrCreateAsync($"deezer-top:{deezerArtistId}", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _cacheFor;
                return await deezerClient.GetTopTracks(deezerArtistId, TopTrackCount);
            });

            if (tracks == null)
            {
                return Result.NotFoundFail<GetArtistTopTracksDto>("Artist not found");
            }

            return Result.Ok(new GetArtistTopTracksDto
            {
                Tracks = [.. tracks.Select(x => new TopTrackItem
                {
                    DeezerId = x.Id,
                    Title = x.Title,
                    AlbumTitle = x.Album?.Title,
                    DurationSeconds = x.Duration,
                    CoverUrl = x.Album?.CoverMedium,
                    HasPreview = !string.IsNullOrWhiteSpace(x.Preview)
                })]
            });
        }

        public async Task<Result<PreviewResult>> GetPreview(long trackId)
        {
            if (!deezerClient.IsConfigured)
            {
                return Result.Fail<PreviewResult>(NotSetUp);
            }

            var preview = await deezerClient.GetPreview(trackId);

            if (preview == null)
            {
                return Result.NotFoundFail<PreviewResult>("Deezer has no preview for this track");
            }

            return Result.Ok(new PreviewResult { Content = preview.Content, ContentType = preview.ContentType, ContentLength = preview.ContentLength });
        }
    }
}
