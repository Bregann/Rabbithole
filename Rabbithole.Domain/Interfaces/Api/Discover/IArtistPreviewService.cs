using Rabbithole.Domain.DTOs.Discover;
using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Discover
{
    public interface IArtistPreviewService
    {
        /// <summary>An artist's most played tracks on Deezer, to preview before requesting</summary>
        Task<Result<GetArtistTopTracksDto>> GetTopTracks(long deezerArtistId);

        /// <summary>A track's 30-second preview</summary>
        Task<Result<PreviewResult>> GetPreview(long trackId);
    }
}
