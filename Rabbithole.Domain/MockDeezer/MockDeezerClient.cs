using Rabbithole.Domain.DTOs.Deezer;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Deezer;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Domain.MockDeezer
{
    /// <summary>
    /// DEBUG-only stand-in for Deezer, used when the DeezerUrl setting is empty. It knows the mock catalogue's artists,
    /// who they're related to and a few top tracks each; previews are short generated clips.
    /// </summary>
    public class MockDeezerClient : IDeezerClient
    {
        private const int PreviewSeconds = 30;

        private readonly MockDeezerData _data = new();

        public bool IsConfigured => true;

        public Task<DeezerArtist[]> SearchArtists(string name, int limit)
        {
            var wanted = name.NormaliseArtistName();
            var matches = _data.Artists
                .Where(x => x.Name.NormaliseArtistName().Contains(wanted))
                .OrderBy(x => x.Name.NormaliseArtistName() == wanted ? 0 : 1)
                .Take(limit);

            return Task.FromResult<DeezerArtist[]>([.. matches]);
        }

        public Task<DeezerTrack[]> SearchTracks(string artistName, string title, int limit)
        {
            var artist = artistName.NormaliseArtistName();
            var wanted = title.NormaliseTitle();
            var matches = _data.TopTracks.Values.SelectMany(x => x)
                .Where(x => (x.Artist?.Name ?? "").NormaliseArtistName() == artist && x.Title.NormaliseTitle().Contains(wanted))
                .Take(limit);

            return Task.FromResult<DeezerTrack[]>([.. matches]);
        }

        public Task<DeezerArtist?> GetArtist(long artistId)
        {
            return Task.FromResult(_data.Artists.FirstOrDefault(x => x.Id == artistId));
        }

        public Task<DeezerArtist[]?> GetRelatedArtists(long artistId, int limit)
        {
            if (!_data.Related.TryGetValue(artistId, out var related))
            {
                return Task.FromResult<DeezerArtist[]?>(null);
            }

            return Task.FromResult<DeezerArtist[]?>([.. related.Take(limit).Select(id => _data.Artists.First(x => x.Id == id))]);
        }

        public Task<DeezerTrack[]?> GetTopTracks(long artistId, int limit)
        {
            return Task.FromResult(_data.TopTracks.TryGetValue(artistId, out var tracks) ? tracks.Take(limit).ToArray() : null);
        }

        public Task<DeezerPreview?> GetPreview(long trackId)
        {
            var track = _data.TopTracks.Values.SelectMany(x => x).FirstOrDefault(x => x.Id == trackId);

            if (track == null || string.IsNullOrEmpty(track.Preview))
            {
                return Task.FromResult<DeezerPreview?>(null);
            }

            var audio = MockMedia.SongWav($"preview-{trackId}", PreviewSeconds);
            return Task.FromResult<DeezerPreview?>(new DeezerPreview { Content = new MemoryStream(audio), ContentType = "audio/wav", ContentLength = audio.Length });
        }
    }
}
