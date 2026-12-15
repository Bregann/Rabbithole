using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Radio.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Api.Radio;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.Radio
{
    /// <summary>
    /// Radio: a queue of library songs like a song, an album or an artist. An album or artist radio starts from up to three
    /// of its most played songs, and their similar songs take turns so no one song steers it. Songs and artists the user
    /// marked "Not for me" are left out (the song it starts from still plays: they asked for it), and so are live
    /// recordings when the user turned that on in Settings.
    /// </summary>
    public class RadioService(
        AppDbContext context,
        INavidromeClient navidromeClient,
        ISimilarSongsService similarSongsService,
        IBlocklistService blocklistService,
        ICurrentUserHelper currentUserHelper) : IRadioService
    {
        // Songs after the first one
        private const int RadioLength = 50;
        private const int MaxSeeds = 3;
        private const string NothingSimilar = "Couldn't find any similar songs in your library";

        public async Task<Result<GetRadioDto>> GetSongRadio(string songId)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var song = await navidromeClient.GetSong(credentials, songId);

            if (song == null)
            {
                return Result.NotFoundFail<GetRadioDto>("Song not found");
            }

            return await BuildRadio($"{song.Title} radio", [song], await SkipsLiveSongs());
        }

        public async Task<Result<GetRadioDto>> GetAlbumRadio(string albumId)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var album = await navidromeClient.GetAlbum(credentials, albumId);

            if (album == null)
            {
                return Result.NotFoundFail<GetRadioDto>("Album not found");
            }

            var skipLive = await SkipsLiveSongs();
            return await BuildRadio($"{album.Name} radio", MostPlayed(album.Song, MaxSeeds, skipLive), skipLive);
        }

        public async Task<Result<GetRadioDto>> GetArtistRadio(string artistId)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var artist = await navidromeClient.GetArtist(credentials, artistId);

            if (artist == null)
            {
                return Result.NotFoundFail<GetRadioDto>("Artist not found");
            }

            // The most played song from each of the most played albums, so the radio covers more than one record
            var albums = await Task.WhenAll(artist.Album
                .OrderByDescending(x => x.PlayCount ?? 0)
                .Take(MaxSeeds)
                .Select(x => navidromeClient.GetAlbum(credentials, x.Id)));

            var skipLive = await SkipsLiveSongs();
            var seeds = albums
                .OfType<NavidromeAlbum>()
                .SelectMany(x => MostPlayed(x.Song, 1, skipLive))
                .ToArray();

            return await BuildRadio($"{artist.Name} radio", seeds, skipLive);
        }

        private async Task<bool> SkipsLiveSongs()
        {
            var userId = currentUserHelper.UserId;
            return await context.Users.Where(x => x.Id == userId).Select(x => x.RadioSkipsLiveSongs).FirstOrDefaultAsync();
        }

        /// <summary>
        /// The most played songs, in album order when none have been played. Live songs aren't picked to start an album
        /// or artist radio when they're left out, unless the album has nothing else
        /// </summary>
        private static NavidromeSong[] MostPlayed(NavidromeSong[] songs, int count, bool skipLive)
        {
            var studio = skipLive ? songs.Where(x => !x.IsLiveRecording()).ToArray() : songs;
            return [.. (studio.Length > 0 ? studio : songs).OrderByDescending(x => x.PlayCount ?? 0).ThenBy(x => x.DiscNumber).ThenBy(x => x.Track).Take(count)];
        }

        private async Task<Result<GetRadioDto>> BuildRadio(string name, NavidromeSong[] seeds, bool skipLive)
        {
            if (seeds.Length == 0)
            {
                return Result.NotFoundFail<GetRadioDto>(NothingSimilar);
            }

            var perSeed = (int)Math.Ceiling(RadioLength / (double)seeds.Length);
            var blocklist = await blocklistService.GetBlocklist();
            var similar = (await Task.WhenAll(seeds.Select(seed => similarSongsService.GetSimilarSongs(seed.Id, perSeed))))
                .Select(list => list.Where(song => !blocklist.IsBlocked(song) && !(skipLive && song.IsLiveRecording())).ToArray())
                .ToArray();

            if (similar.All(x => x.Length == 0))
            {
                return Result.NotFoundFail<GetRadioDto>(NothingSimilar);
            }

            // The first seed starts the radio, then each seed's similar songs take turns
            List<NavidromeSong> songs = [seeds[0]];
            HashSet<string> added = [seeds[0].Id];

            for (var rank = 0; rank < similar.Max(x => x.Length) && songs.Count <= RadioLength; rank++)
            {
                foreach (var list in similar)
                {
                    if (rank < list.Length && songs.Count <= RadioLength && added.Add(list[rank].Id))
                    {
                        songs.Add(list[rank]);
                    }
                }
            }

            var radio = SpreadOutArtists(songs);
            Log.Information($"[Radio] {name}: {radio.Length} songs from {seeds.Length} seed(s)");

            return Result.Ok(new GetRadioDto
            {
                Name = name,
                Songs = [.. radio.Select(x => x.ToSongItem())]
            });
        }

        /// <summary>
        /// Similar songs bunch up by artist (a song sounds most like the rest of its album), so play the next song by a
        /// different artist where there is one, otherwise keep the order
        /// </summary>
        private static NavidromeSong[] SpreadOutArtists(List<NavidromeSong> songs)
        {
            List<NavidromeSong> waiting = [.. songs.Skip(1)];
            List<NavidromeSong> spread = [songs[0]];

            while (waiting.Count > 0)
            {
                var lastArtist = spread[^1].Artist;
                var next = waiting.FirstOrDefault(x => !string.Equals(x.Artist, lastArtist, StringComparison.OrdinalIgnoreCase)) ?? waiting[0];

                spread.Add(next);
                waiting.Remove(next);
            }

            return [.. spread];
        }
    }
}
