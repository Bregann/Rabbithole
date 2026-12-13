using Rabbithole.Domain.DTOs.Discover;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Discover;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;

namespace Rabbithole.Domain.Services.WrapUp
{
    public class WrapUpLibraryService(INavidromeClient navidromeClient, ILibraryMatchService libraryMatchService, ICurrentUserHelper currentUserHelper) : IWrapUpLibraryService
    {
        private const int SearchCount = 10;

        // The saved playlist looks up 100 songs at a time; a few at once keeps Navidrome responsive for everyone else
        private const int MaxConcurrentLookups = 4;

        public async Task<SongItem?[]> FindSongs(WrapUpSongGroup[] songs)
        {
            var credentials = await currentUserHelper.GetCredentials();

            // Songs played in Rabbithole kept their id; one removed from the library since is looked for by name instead
            var byId = await Throttled(songs, x => x.SongId == null ? Task.FromResult<NavidromeSong?>(null) : navidromeClient.GetSong(credentials, x.SongId));

            var missing = songs.Select((song, index) => (song, index)).Where(x => byId[x.index] == null).ToArray();
            var matched = await libraryMatchService.MatchSongs([.. missing.Select(x => new SongMatchQuery
            {
                Title = x.song.Title,
                ArtistCredit = x.song.ArtistName,
                ArtistNames = x.song.ArtistName.SplitArtistCredit(),
                RecordingMbid = x.song.RecordingMbid
            })]);

            for (var i = 0; i < missing.Length; i++)
            {
                byId[missing[i].index] = matched[i];
            }

            return [.. byId.Select(x => x?.ToSongItem())];
        }

        public async Task<AlbumSummaryItem?[]> FindAlbums(WrapUpAlbumGroup[] albums)
        {
            var credentials = await currentUserHelper.GetCredentials();

            var found = await Throttled(albums, async album =>
            {
                var byId = album.AlbumId == null ? null : await navidromeClient.GetAlbum(credentials, album.AlbumId);

                if (byId != null)
                {
                    return byId;
                }

                var name = album.Name.NormaliseTitle();
                var artist = album.ArtistName.NormaliseArtistName();
                var results = await navidromeClient.Search(credentials, album.Name, 0, SearchCount, 0);

                return results.Album.FirstOrDefault(x => x.Name.NormaliseTitle() == name && (x.Artist ?? "").NormaliseArtistName() == artist);
            });

            return [.. found.Select(x => x?.ToAlbumSummaryItem())];
        }

        public async Task<ArtistSummaryItem?[]> FindArtists(WrapUpArtistGroup[] artists)
        {
            var credentials = await currentUserHelper.GetCredentials();

            var found = await Throttled(artists, async artist =>
            {
                var byId = artist.ArtistId == null ? null : await navidromeClient.GetArtist(credentials, artist.ArtistId);

                if (byId != null)
                {
                    return byId;
                }

                var name = artist.Name.NormaliseArtistName();
                var results = await navidromeClient.Search(credentials, artist.Name, SearchCount, 0, 0);

                return results.Artist.FirstOrDefault(x => x.Name.NormaliseArtistName() == name);
            });

            return [.. found.Select(x => x?.ToArtistSummaryItem())];
        }

        private static async Task<TResult?[]> Throttled<TItem, TResult>(TItem[] items, Func<TItem, Task<TResult?>> lookUp)
        {
            using var gate = new SemaphoreSlim(MaxConcurrentLookups);

            return await Task.WhenAll(items.Select(async item =>
            {
                await gate.WaitAsync();

                try
                {
                    return await lookUp(item);
                }
                finally
                {
                    gate.Release();
                }
            }));
        }
    }
}
