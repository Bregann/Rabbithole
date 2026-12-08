using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.Interfaces.Api.Discord;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Discord;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Discord
{
    public class DiscordCoverService(IPresenceCoverStore presenceCoverStore, IUserCredentialsHelper userCredentialsHelper, INavidromeClient navidromeClient) : IDiscordCoverService
    {
        private const string ExpiredError = "This cover link has expired";

        /// <summary>Discord shows the cover at most a few hundred pixels across</summary>
        private const int CoverArtSize = 512;

        public async Task<Result<CoverArtResult>> GetPresenceCoverArt(string code)
        {
            var cover = presenceCoverStore.Get(code);
            var credentials = cover == null ? null : await userCredentialsHelper.GetCredentials(cover.UserId);

            if (cover == null || credentials == null)
            {
                return Result.UnauthorizedFail<CoverArtResult>(ExpiredError);
            }

            var art = await navidromeClient.GetCoverArt(credentials, cover.CoverArtId, CoverArtSize);

            if (art == null)
            {
                return Result.NotFoundFail<CoverArtResult>("Cover art not found");
            }

            return Result.Ok(new CoverArtResult { Content = art.Content, ContentType = art.ContentType });
        }
    }
}
