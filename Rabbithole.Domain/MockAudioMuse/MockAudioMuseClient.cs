using Rabbithole.Domain.DTOs.AudioMuse;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.AudioMuse;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Domain.MockAudioMuse
{
    /// <summary>
    /// DEBUG-only stand-in for AudioMuse, used with the mock library. Songs sound alike when their albums sit close
    /// together in the mock library. The newest album hasn't been analysed yet, so its radio falls back to Navidrome's
    /// similar songs, as it would for a song added since AudioMuse's last run.
    /// </summary>
    public class MockAudioMuseClient : IAudioMuseClient
    {
        // AudioMuse limits songs per artist by default, so one artist can't fill the list
        private const int MaxPerArtist = 3;

        private readonly NavidromeSong[] _analysed;
        private readonly Dictionary<string, int> _albumOrder;

        public MockAudioMuseClient()
        {
            var library = new MockLibraryData();
            var newestAlbumId = library.Albums.OrderByDescending(x => x.Created).First().Id;

            _analysed = [.. library.Songs.Where(x => x.AlbumId != newestAlbumId)];
            _albumOrder = library.Albums.Select((album, index) => (album.Id, index)).ToDictionary(x => x.Id, x => x.index);
        }

        public Task<AudioMuseSimilarTrack[]?> GetSimilarTracks(string songId, int count)
        {
            var song = _analysed.FirstOrDefault(x => x.Id == songId);

            if (song == null)
            {
                return Task.FromResult<AudioMuseSimilarTrack[]?>(null);
            }

            var closest = _analysed
                .Where(x => x.Id != songId)
                .Select(x => (Song: x, Distance: Math.Abs(Position(x) - Position(song))))
                .OrderBy(x => x.Distance)
                .ThenBy(x => x.Song.Id);

            var perArtist = new Dictionary<string, int>();
            var tracks = new List<AudioMuseSimilarTrack>();

            foreach (var (similar, distance) in closest)
            {
                var artist = similar.Artist ?? "";
                perArtist[artist] = perArtist.GetValueOrDefault(artist) + 1;

                if (perArtist[artist] > MaxPerArtist)
                {
                    continue;
                }

                tracks.Add(new AudioMuseSimilarTrack
                {
                    ItemId = similar.Id,
                    Title = similar.Title,
                    Author = similar.Artist,
                    Album = similar.Album,
                    Distance = Math.Round(distance, 3)
                });

                if (tracks.Count == count)
                {
                    break;
                }
            }

            return Task.FromResult<AudioMuseSimilarTrack[]?>([.. tracks]);
        }

        /// <summary>Where a song sits on a made-up line of sound: its album's place in the library, plus a little for the song</summary>
        private double Position(NavidromeSong song)
        {
            return _albumOrder.GetValueOrDefault(song.AlbumId ?? "") + (StableHash.Of(song.Id) % 100 / 100.0);
        }
    }
}
