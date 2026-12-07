using Rabbithole.Domain.DTOs.Lrclib;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Lrclib;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Domain.MockLrclib
{
    /// <summary>
    /// DEBUG-only stand-in for LRCLIB, used with the mock Navidrome. It knows the songs on MockLyrics.LrclibAlbumIds (synced
    /// lyrics) and the instrumentals, like LRCLIB it matches on artist, title and album, and it has nothing else.
    /// </summary>
    public class MockLrclibClient : ILrclibClient
    {
        private readonly MockLibraryData _data = new();

        public Task<LrclibTrack?> GetLyrics(string artist, string title, string album, int durationSeconds)
        {
            var song = _data.Songs.FirstOrDefault(x =>
                string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase)
                && string.Equals(x.Artist, artist, StringComparison.OrdinalIgnoreCase)
                && string.Equals(x.Album, album, StringComparison.OrdinalIgnoreCase)
                && Math.Abs(x.Duration - durationSeconds) <= 2);

            if (song == null)
            {
                return Task.FromResult<LrclibTrack?>(null);
            }

            if (MockLyrics.LrclibInstrumentalTitles.Contains(song.Title))
            {
                return Task.FromResult<LrclibTrack?>(Track(song, instrumental: true, synced: null));
            }

            if (!MockLyrics.LrclibAlbumIds.Contains(song.AlbumId))
            {
                return Task.FromResult<LrclibTrack?>(null);
            }

            return Task.FromResult<LrclibTrack?>(Track(song, instrumental: false, MockLyrics.ToLrc(MockLyrics.Lines(song))));
        }

        private static LrclibTrack Track(NavidromeSong song, bool instrumental, string? synced) => new()
        {
            Id = StableHash.Of(song.Id),
            TrackName = song.Title,
            ArtistName = song.Artist,
            AlbumName = song.Album,
            Duration = song.Duration,
            Instrumental = instrumental,
            SyncedLyrics = synced,
            PlainLyrics = synced == null ? null : string.Join('\n', MockLyrics.Lines(song).Select(x => x.Text))
        };
    }
}
