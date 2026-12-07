using Rabbithole.Domain.DTOs.AudioMuse;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Api.Radio;
using Rabbithole.Domain.Interfaces.Helpers.AudioMuse;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Serilog;

namespace Rabbithole.Domain.Services.Radio
{
    public class SimilarSongsService(IAudioMuseClient audioMuseClient, INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : ISimilarSongsService
    {
        // AudioMuse only gives ids, so each song is looked up in Navidrome; keep that from flooding it
        private const int MaxConcurrentLookups = 8;

        public async Task<NavidromeSong[]> GetSimilarSongs(string songId, int count)
        {
            var credentials = await currentUserHelper.GetCredentials();
            var tracks = await GetAudioMuseTracks(songId, count);

            if (tracks is { Length: > 0 })
            {
                var ids = tracks.Select(x => x.ItemId).Where(id => id != songId).Distinct().ToArray();
                var songs = await LookUpSongs(credentials, ids);

                if (songs.Length > 0)
                {
                    return songs;
                }
            }

            var similar = await navidromeClient.GetSimilarSongs(credentials, songId, count);
            return [.. similar.Where(x => x.Id != songId).DistinctBy(x => x.Id)];
        }

        /// <summary>Radio should still play when AudioMuse is down, so a failure falls back to Navidrome instead of failing the request</summary>
        private async Task<AudioMuseSimilarTrack[]?> GetAudioMuseTracks(string songId, int count)
        {
            try
            {
                return await audioMuseClient.GetSimilarTracks(songId, count);
            }
            catch (ExternalServiceException ex)
            {
                Log.Warning($"[Radio] AudioMuse failed for {songId}, so using Navidrome's similar songs: {ex.Message}");
                return null;
            }
        }

        /// <summary>In AudioMuse's order. Songs Navidrome no longer has (deleted since AudioMuse's last run) are left out</summary>
        private async Task<NavidromeSong[]> LookUpSongs(NavidromeCredentials credentials, string[] songIds)
        {
            using var gate = new SemaphoreSlim(MaxConcurrentLookups);

            var songs = await Task.WhenAll(songIds.Select(async id =>
            {
                await gate.WaitAsync();

                try
                {
                    return await navidromeClient.GetSong(credentials, id);
                }
                finally
                {
                    gate.Release();
                }
            }));

            return [.. songs.OfType<NavidromeSong>()];
        }
    }
}
