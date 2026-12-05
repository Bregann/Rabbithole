using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.Interfaces.Api.Library;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Library
{
    public class LibraryCoverArtService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : ILibraryCoverArtService
    {
        // Covers are only ever shown at a few sizes; snapping to them keeps the browser cache effective
        private static readonly int[] _sizes = [64, 160, 300, 600];

        public async Task<Result<CoverArtResult>> GetCoverArt(string coverArtId, int size)
        {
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
