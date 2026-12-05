using Rabbithole.Domain.DTOs.Library.Requests;
using Rabbithole.Domain.Interfaces.Api.Library;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Library
{
    /// <summary>Favourites are Subsonic stars, so they show up in every other Navidrome client too</summary>
    public class LibraryFavouritesService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : ILibraryFavouritesService
    {
        public async Task<Result> SetFavourite(SetFavouriteRequest request)
        {
            var credentials = await currentUserHelper.GetCredentials();

            if (!await navidromeClient.SetStarred(credentials, request.Id, request.IsFavourite))
            {
                return Result.NotFoundFail("Song not found");
            }

            Log.Information($"[Library] {credentials.Username} set favourite {request.Id} to {request.IsFavourite}");
            return Result.Ok();
        }
    }
}
