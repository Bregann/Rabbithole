using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Discover.Responses;
using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Discover;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.ListenBrainz;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;

namespace Rabbithole.Domain.Services.Discover
{
    public class DiscoverService(
        AppDbContext context,
        IListenBrainzClient listenBrainzClient,
        INavidromeClient navidromeClient,
        ICurrentUserHelper currentUserHelper) : IDiscoverService
    {
        // ListenBrainz keeps old playlists in the list too; this reaches back far enough to find the newest of each kind
        private const int PlaylistsToRead = 25;
        private const int MadeForYouSize = 8;
        private const int TopArtistCount = 12;

        /// <summary>The playlists people come back to each week go first; anything else follows, newest first</summary>
        private static readonly string[] _kindOrder = ["weekly-exploration", "weekly-jams", "daily-jams"];

        public async Task<GetDiscoverDto> GetDiscover()
        {
            var userId = currentUserHelper.UserId;
            var username = await context.Users.Where(x => x.Id == userId).Select(x => x.ListenBrainzUsername).FirstOrDefaultAsync();

            if (username == null)
            {
                return new GetDiscoverDto();
            }

            var playlistsTask = listenBrainzClient.GetCreatedForPlaylists(username, PlaylistsToRead);
            var topArtistsTask = listenBrainzClient.GetTopArtists(username, ListenBrainzStatsRange.Month, TopArtistCount);
            await Task.WhenAll(playlistsTask, topArtistsTask);

            return new GetDiscoverDto
            {
                ListenBrainzUsername = username,
                MadeForYou = GetMadeForYou(playlistsTask.Result ?? []),
                TopArtists = await GetTopArtists(topArtistsTask.Result ?? [])
            };
        }

        private static MadeForYouPlaylistItem[] GetMadeForYou(ListenBrainzPlaylist[] playlists)
        {
            return [.. playlists
                .Select(x => x.ToMadeForYouPlaylistItem())
                .GroupBy(x => x.Kind)
                .Select(x => x.OrderByDescending(p => p.CreatedAt).First())
                .OrderBy(x => Array.IndexOf(_kindOrder, x.Kind) is var position and >= 0 ? position : _kindOrder.Length)
                .ThenByDescending(x => x.CreatedAt)
                .Take(MadeForYouSize)];
        }

        /// <summary>Pairs each artist with the library's copy, so the app can open their page</summary>
        private async Task<TopArtistItem[]> GetTopArtists(ListenBrainzArtistStat[] stats)
        {
            if (stats.Length == 0)
            {
                return [];
            }

            var credentials = await currentUserHelper.GetCredentials();
            var libraryArtists = (await navidromeClient.GetArtists(credentials))
                .GroupBy(x => x.Name.NormaliseArtistName())
                .ToDictionary(x => x.Key, x => x.First());

            return [.. stats.Select(x => new TopArtistItem
            {
                Name = x.ArtistName,
                ListenCount = x.ListenCount,
                LibraryArtist = libraryArtists.GetValueOrDefault(x.ArtistName.NormaliseArtistName())?.ToArtistSummaryItem()
            })];
        }
    }
}
