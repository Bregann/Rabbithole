using Rabbithole.Domain.DTOs.Deezer;
using Rabbithole.Domain.MockLidarr;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Domain.MockDeezer
{
    /// <summary>
    /// The mock Deezer's artists: everyone in the mock catalogue, with who's related to whom and a few top tracks each, so
    /// the graph links the library's artists to ones it doesn't have (and the mock Lidarr can fetch them).
    /// </summary>
    public class MockDeezerData
    {
        public const long FirstArtistId = 4100;

        private static readonly Dictionary<string, string[]> _related = new()
        {
            ["The Lowlands"] = ["Ada Wren", "Cinder Coast", "Harbour & Hill", "Marlow Pike", "Mara Lune", "Saltmarsh", "Low Sun Choir", "Kestrel & Vine"],
            ["Ada Wren"] = ["The Lowlands", "Mara Lune", "Harbour & Hill", "Fennel & Frost", "Willow Ash", "Juno Grey", "The Quiet Hours"],
            ["Cinder Coast"] = ["Paper Satellites", "Atlas Drift", "The Hollow Sound", "Ember Fields", "The Lowlands", "Odessa Fox"],
            ["Mara Lune"] = ["Ada Wren", "Fennel & Frost", "Low Sun Choir", "Willow Ash", "The Quiet Hours", "Harbour & Hill"],
            ["Kestrel & Vine"] = ["Paper Satellites", "Neon Orchard", "Atlas Drift", "Odessa Fox", "Juno Grey", "The Hollow Sound"],
            ["Neon Orchard"] = ["Kestrel & Vine", "Ember Fields", "Paper Satellites", "Odessa Fox", "Cinder Coast", "Atlas Drift"],
            ["Marlow Pike"] = ["Saltmarsh", "Harbour & Hill", "The Tall Pines", "The Lowlands", "Low Sun Choir", "Fennel & Frost"],
            ["Juno Grey"] = ["Odessa Fox", "Kestrel & Vine", "Ada Wren", "The Quiet Hours", "Paper Satellites", "Willow Ash"],
            ["The Tall Pines"] = ["Willow Ash", "Marlow Pike", "Fennel & Frost", "Atlas Drift", "Saltmarsh", "Harbour & Hill"],
            ["Harbour & Hill"] = ["Marlow Pike", "Saltmarsh", "The Lowlands", "Ada Wren", "Low Sun Choir", "The Quiet Hours"],
            ["Paper Satellites"] = ["Cinder Coast", "Kestrel & Vine", "The Hollow Sound", "Atlas Drift", "Neon Orchard", "Ember Fields"]
        };

        private static readonly string[] _trackWords =
        [
            "Lantern", "Undertow", "Northern", "Glass", "Static", "Harbour", "Ember", "Orbit", "Paper", "Tide", "Frost", "Signal",
            "Meridian", "Hollow", "Velvet", "Copper", "Drift", "Evening", "Fable", "Wildflower", "Satellite", "Low Light", "Morning", "Shoreline"
        ];

        public DeezerArtist[] Artists { get; }
        public Dictionary<long, long[]> Related { get; }
        public Dictionary<long, DeezerTrack[]> TopTracks { get; }

        public MockDeezerData()
        {
            var catalogue = MockCatalogue.Artists;

            Artists = [.. catalogue.Select((artist, index) => new DeezerArtist
            {
                Id = FirstArtistId + index,
                Name = artist.Name,
                PictureMedium = MockCatalogue.CoverDataUrl(artist.Name),
                PictureBig = MockCatalogue.CoverDataUrl(artist.Name),
                NbAlbum = artist.Albums.Length,
                NbFan = 1200 + (StableHash.Of(artist.Name) % 240000)
            })];

            var byName = Artists.ToDictionary(x => x.Name, x => x.Id);

            // Artists without their own list get six neighbours picked from everyone else
            Related = Artists.ToDictionary(x => x.Id, x => _related.TryGetValue(x.Name, out var names)
                ? names.Select(name => byName[name]).ToArray()
                : Artists.Where(other => other.Id != x.Id).OrderBy(other => StableHash.Of($"{x.Name}:{other.Name}")).Take(6).Select(other => other.Id).ToArray());

            TopTracks = catalogue.Select((artist, index) => (Id: FirstArtistId + index, Tracks: TracksFor(FirstArtistId + index, artist)))
                .ToDictionary(x => x.Id, x => x.Tracks);
        }

        private DeezerTrack[] TracksFor(long artistId, MockCatalogue.MockCatalogueArtist artist)
        {
            return [.. Enumerable.Range(0, 5).Select(i =>
            {
                var album = artist.Albums[i % artist.Albums.Length];
                var hash = StableHash.Of($"{artist.Name}:{i}");
                var title = i == 0 ? album.Title : $"{_trackWords[hash % _trackWords.Length]} {_trackWords[hash / 7 % _trackWords.Length]}";

                return new DeezerTrack
                {
                    Id = (artistId * 100) + i,
                    Title = title,
                    Duration = 170 + (hash % 120),
                    Rank = 900000 - (i * 50000),

                    // One track per artist has no preview, as happens on Deezer
                    Preview = i == 4 ? "" : $"mock-preview:{(artistId * 100) + i}",
                    Artist = new DeezerTrackArtist { Id = artistId, Name = artist.Name },
                    Album = new DeezerTrackAlbum { Id = artistId * 10 + (i % artist.Albums.Length), Title = album.Title, CoverMedium = MockCatalogue.CoverDataUrl($"{artist.Name}:{album.Title}") }
                };
            })];
        }
    }
}
