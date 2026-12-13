using Rabbithole.Domain.MockNavidrome;
using System.Security.Cryptography;
using System.Text;

namespace Rabbithole.Domain.MockLidarr
{
    /// <summary>
    /// The made-up MusicBrainz the DEBUG mock Lidarr and mock Deezer share: the mock library's artists (with a few albums
    /// the library doesn't have) and the artists ListenBrainz and the graph suggest, so a request can be followed from
    /// Discover or the graph all the way to "Imported".
    /// </summary>
    public static class MockCatalogue
    {
        public record MockCatalogueAlbum(string Title, int Year, string AlbumType, int TrackCount, bool InLibrary);

        public record MockCatalogueArtist(string Name, string ArtistType, string Overview, MockCatalogueAlbum[] Albums, string[]? Genres = null);

        private static readonly (string Background, string Glow)[] _palette =
        [
            ("#1F3A4D", "#E8B04A"), ("#3D1F2E", "#F07C5A"), ("#1E2B1F", "#9BD36A"), ("#22203A", "#C9C2F0"),
            ("#3A2A12", "#F2D3A0"), ("#2B1C3F", "#E86AA6"), ("#0F2E33", "#5CC8C1"), ("#2E2A10", "#E8D95C")
        ];

        public static readonly MockCatalogueArtist[] Artists =
        [
            new("The Lowlands", "Group", "Coastal indie four-piece from the flatlands.",
            [
                new("Paper Moons", 2024, "Album", 8, true),
                new("Small Hours", 2021, "Album", 10, false),
                new("Tidewater EP", 2019, "EP", 4, false),
                new("Lighthouse Keeper", 2025, "Single", 1, false)
            ], ["Indie", "Rock"]),
            new("Marlow Pike", "Person", "Folk songs about the sea and the people who wait for it.",
            [
                new("Saltwater Hymns", 2023, "Album", 6, true),
                new("Harbour Wall", 2020, "Album", 9, false)
            ], ["Folk"]),
            new("Neon Orchard", "Group", "Synth-pop grown under glass.",
            [
                new("Static Bloom", 2025, "Album", 7, true),
                new("Photosynthesis Remixes", 2025, "EP", 5, false)
            ], ["Synth-pop", "Electronic"]),
            new("Kestrel & Vine", "Group", "Space-age dream pop duo.", [new("Low Orbit", 2022, "Album", 6, true), new("Escape Velocity", 2024, "Album", 11, false)]),
            new("Juno Grey", "Person", "Late-night radio soul.", [new("After Hours Radio", 2024, "Album", 5, true), new("Dial Tone Sessions", 2025, "EP", 4, false)]),
            new("The Tall Pines", "Group", "Americana from the northern woods.", [new("Northbound", 2020, "Album", 7, true), new("Timberline", 2023, "Album", 10, false)]),
            new("Ada Wren", "Person", "Singer-songwriter writing about glass, water and light.",
            [
                new("Glass Harbour", 2021, "Album", 6, true),
                new("Paper Boats", 2019, "Album", 5, true),
                new("Tideline", 2025, "Album", 11, false),
                new("Lantern", 2024, "Single", 1, false),
                new("Undertow", 2023, "Single", 2, false)
            ], ["Singer-songwriter", "Folk"]),
            new("Cinder Coast", "Group", "Sun-bleached guitar pop.", [new("Afterglow Avenue", 2024, "Album", 11, false), new("Ember Lines", 2022, "EP", 5, false)]),
            new("The Hollow Sound", "Group", "Post-rock with copper-wire guitars.", [new("Copper Wire", 2023, "Album", 9, false)]),
            new("Mara Lune", "Person", "Nordic folk electronica.", [new("Northern Echoes", 2025, "Album", 12, false), new("Signal Fires", 2023, "Single", 2, false)]),
            new("Paper Satellites", "Group", "Fuzzy shoegaze in orbit.", [new("Velvet Static", 2024, "Album", 10, false)]),
            new("Odessa Fox", "Person", "Glasshouse R&B.", [new("Glasshouse", 2025, "Album", 12, false)]),
            new("Harbour & Hill", "Group", "Two voices, one harbour.", [new("Tidal Maps", 2022, "Album", 9, false)]),
            new("Saltmarsh", "Group", "Brackish slowcore.", [new("Brackish", 2023, "Album", 8, false)]),
            new("Low Sun Choir", "Group", "A choir for the end of the day.", [new("Evensong", 2024, "Album", 10, false)]),
            new("Fennel & Frost", "Group", "Winter chamber folk.", [new("Winter Garden", 2021, "Album", 9, false)]),
            new("Atlas Drift", "Person", "Wide-screen synthwave.", [new("Long Way Round", 2025, "Album", 12, false)]),
            new("Willow Ash", "Person", "Quiet piano songs.", [new("Kindling", 2022, "Album", 8, false)]),
            new("Ember Fields", "Group", "Prairie electronica.", [new("Prairie Static", 2023, "Album", 10, false)]),
            new("The Quiet Hours", "Group", "Lamplit lullabies.", [new("Lamplight", 2020, "Album", 9, false)])
        ];

        /// <summary>A MusicBrainz-shaped id that's the same every run</summary>
        public static string ForeignId(string seed)
        {
            return new Guid(MD5.HashData(Encoding.UTF8.GetBytes(seed))).ToString();
        }

        public static string ArtistId(MockCatalogueArtist artist) => ForeignId($"artist:{artist.Name}");

        public static string AlbumId(MockCatalogueArtist artist, MockCatalogueAlbum album) => ForeignId($"album:{artist.Name}:{album.Title}");

        /// <summary>A generated cover as a data URL, as the mocks have no image server</summary>
        public static string CoverDataUrl(string seed)
        {
            var (background, glow) = _palette[StableHash.Of(seed) % _palette.Length];
            return $"data:image/svg+xml;base64,{Convert.ToBase64String(MockMedia.CoverArtSvg(background, glow, seed))}";
        }
    }
}
