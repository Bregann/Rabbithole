namespace Rabbithole.Domain.MockListenBrainz
{
    /// <summary>
    /// The made-up ListenBrainz account the DEBUG mock serves, written against the mock library: some songs are in it
    /// (a few credited or titled differently, to show the matching), the rest are new to it.
    /// </summary>
    public static class MockListenBrainzData
    {
        public record MockTrack(string Title, string Artist, string Album, int DurationSeconds);

        public record MockPlaylist(string Kind, string Name, string Description, int DaysAgo, MockTrack[] Tracks);

        public static readonly MockPlaylist[] Playlists =
        [
            new("weekly-exploration", "Weekly Exploration",
                "<p>The ListenBrainz Weekly Exploration playlist helps you discover new music! It may require active listening and skips. "
                + "The playlist features tracks you haven't heard before, selected by a collaborative filtering algorithm.</p>",
                0,
                [
                    new("Sea Glass", "Ada Wren", "Glass Harbour", 214),
                    new("Afterglow Avenue", "Cinder Coast", "Afterglow Avenue", 241),
                    new("Weightless", "Kestrel and Vine", "Low Orbit", 233),
                    new("Copper Wire", "The Hollow Sound", "Copper Wire", 198),
                    new("Signal Fires", "Mara Lune", "Northern Echoes", 262),
                    new("Pollen Count (2025 Remaster)", "Neon Orchard", "Static Bloom", 187),
                    new("Velvet Static", "Paper Satellites", "Velvet Static", 226),
                    new("Glasshouse", "Odessa Fox feat. Juno Grey", "Glasshouse", 249),
                    new("Frequency", "Juno Grey", "After Hours Radio", 205),
                    new("Slow Return", "Harbour & Hill", "Tidal Maps", 271),
                    new("Quiet Engine (feat. Juno Grey)", "The Lowlands feat. Juno Grey", "Paper Moons", 238),
                    new("Ember Lines", "Cinder Coast", "Afterglow Avenue", 219)
                ]),
            new("weekly-jams", "Weekly Jams",
                "<p>The ListenBrainz Weekly Jams playlist features songs that you have listened to before, arranged into a comfortable playlist "
                + "that doesn't require active listening on your part.</p>",
                0,
                [
                    new("Harbour Lights", "The Lowlands", "Paper Moons", 244),
                    new("Tidewater", "Marlow Pike", "Saltwater Hymns", 212),
                    new("Half Light", "Ada Wren", "Glass Harbour", 257),
                    new("Satellite Heart", "Kestrel & Vine", "Low Orbit", 203),
                    new("Northern Line - 2024 Remaster", "Tall Pines", "Northbound", 231),
                    new("Overgrown", "Neon Orchard", "Static Bloom", 199),
                    new("Lanterns", "The Lowlands", "Paper Moons", 222),
                    new("Timber", "The Tall Pines", "Northbound", 189)
                ]),
            new("daily-jams", "Daily Jams",
                "We made this Daily Jams playlist from your recommended tracks to create a comfortable playlist of music you've not listened to recently.",
                1,
                [
                    new("Brine", "Marlow Pike", "Saltwater Hymns", 201),
                    new("Rain Gauge", "Ada Wren", "Paper Boats", 236),
                    new("Greenhouse", "Neon Orchard", "Static Bloom", 248),
                    new("Ground Control", "Kestrel & Vine", "Low Orbit", 214),
                    new("First Snow", "The Tall Pines", "Northbound", 263),
                    new("Late Request", "Juno Grey", "After Hours Radio", 192)
                ]),
            new("top-discoveries-of-2025", "Top Discoveries of 2025",
                "<p>Your top discoveries of 2025: the songs you found this year and kept coming back to.</p>",
                40,
                [
                    new("Overgrown", "Neon Orchard", "Static Bloom", 199),
                    new("Copper Wire", "The Hollow Sound", "Copper Wire", 198),
                    new("Satellite Heart", "Kestrel & Vine", "Low Orbit", 203),
                    new("Signal Fires", "Mara Lune", "Northern Echoes", 262),
                    new("Dial Tone", "Juno Grey", "After Hours Radio", 228)
                ])
        ];

        public static readonly (string Artist, int ListenCount)[] TopArtists =
        [
            ("The Lowlands", 142),
            ("Ada Wren", 118),
            ("Cinder Coast", 96),
            ("Kestrel & Vine", 87),
            ("Marlow Pike", 64),
            ("Mara Lune", 51),
            ("Neon Orchard", 47),
            ("The Tall Pines", 33),
            ("Juno Grey", 29),
            ("Paper Satellites", 18)
        ];
    }
}
