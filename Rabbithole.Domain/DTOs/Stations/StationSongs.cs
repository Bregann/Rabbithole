using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.DTOs.Stations
{
    /// <summary>A batch of a station's songs, before the host's breaks go in. Internal only</summary>
    public class StationSongs
    {
        public required string Name { get; init; }

        /// <summary>The station's clip pool key: "library", "genre:rock", "decade:1990", "playlist:abc"</summary>
        public required string Key { get; init; }

        public NavidromeSong[] Songs { get; init; } = [];
    }
}
