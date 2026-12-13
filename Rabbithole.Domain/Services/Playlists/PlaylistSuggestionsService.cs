using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Playlists.Responses;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Api.Playlists;
using Rabbithole.Domain.Interfaces.Api.Radio;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Playlists
{
    /// <summary>
    /// "Songs that fit this playlist", built on radio's similar songs (AudioMuse, else Navidrome). A few songs spread
    /// across the playlist are the seeds; a song several seeds agree on fits best. Anything already in the playlist is
    /// left out, also as another copy of the same song (same artist and title on another album).
    /// </summary>
    public class PlaylistSuggestionsService(
        INavidromeClient navidromeClient,
        ISimilarSongsService similarSongsService,
        ICurrentUserHelper currentUserHelper) : IPlaylistSuggestionsService
    {
        private const int MaxSeeds = 6;
        private const int PerSeed = 12;
        private const int MaxSuggestions = 12;

        public async Task<Result<GetPlaylistSuggestionsDto>> GetPlaylistSuggestions(string playlistId)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var playlist = await navidromeClient.GetPlaylist(credentials, playlistId);

            if (playlist == null)
            {
                return Result.NotFoundFail<GetPlaylistSuggestionsDto>("Playlist not found");
            }

            if (playlist.Entry.Length == 0)
            {
                return Result.Ok(new GetPlaylistSuggestionsDto());
            }

            var seeds = PickSeeds(playlist.Entry);
            var similar = await Task.WhenAll(seeds.Select(seed => similarSongsService.GetSimilarSongs(seed.Id, PerSeed)));

            var inPlaylist = playlist.Entry.Select(x => x.Id).ToHashSet();
            var playlistKeys = playlist.Entry.Select(SongKey).ToHashSet();

            // Each seed's list votes for its songs, closer songs counting more; more seeds agreeing beats one close match
            var scores = new Dictionary<string, (NavidromeSong Song, double Score, int FirstSeen)>();
            var order = 0;

            foreach (var list in similar)
            {
                for (var rank = 0; rank < list.Length; rank++)
                {
                    var song = list[rank];

                    if (inPlaylist.Contains(song.Id) || playlistKeys.Contains(SongKey(song)))
                    {
                        continue;
                    }

                    var vote = 1 + (double)(list.Length - rank) / list.Length;
                    scores[song.Id] = scores.TryGetValue(song.Id, out var existing)
                        ? (existing.Song, existing.Score + vote, existing.FirstSeen)
                        : (song, vote, order++);
                }
            }

            var songs = scores.Values
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.FirstSeen)
                .Select(x => x.Song)
                .DistinctBy(SongKey)
                .Take(MaxSuggestions)
                .Select(x => x.ToSongItem());

            return Result.Ok(new GetPlaylistSuggestionsDto { Songs = [.. songs] });
        }

        /// <summary>Up to MaxSeeds songs spread evenly through the playlist, so a long playlist's whole range counts</summary>
        private static NavidromeSong[] PickSeeds(NavidromeSong[] entries)
        {
            var distinct = entries.DistinctBy(x => x.Id).ToArray();

            if (distinct.Length <= MaxSeeds)
            {
                return distinct;
            }

            return [.. Enumerable.Range(0, MaxSeeds).Select(i => distinct[i * distinct.Length / MaxSeeds])];
        }

        private static string SongKey(NavidromeSong song) => $"{(song.Artist ?? "").NormaliseArtistName()}|{song.Title.NormaliseTitle()}";
    }
}
