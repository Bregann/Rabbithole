using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Library;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Library
{
    public class LibrarySearchService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : ILibrarySearchService
    {
        public async Task<Result<SearchLibraryDto>> Search(string query)
        {
            var trimmed = query.Trim();

            if (trimmed.Length == 0)
            {
                return Result.Fail<SearchLibraryDto>("Type something to search for");
            }

            var credentials = await currentUserHelper.GetCredentials();
            var result = await navidromeClient.Search(credentials, trimmed, 6, 12, 30);

            return Result.Ok(new SearchLibraryDto
            {
                Artists = [.. result.Artist.Select(x => x.ToArtistSummaryItem())],
                Albums = [.. result.Album.Select(x => x.ToAlbumSummaryItem())],
                Songs = [.. result.Song.Select(x => x.ToSongItem())]
            });
        }
    }
}
