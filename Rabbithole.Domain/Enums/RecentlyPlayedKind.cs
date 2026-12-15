namespace Rabbithole.Domain.Enums
{
    /// <summary>What was started: Home's "Recently played" shows it as it was played</summary>
    public enum RecentlyPlayedKind
    {
        Album,
        Playlist,
        Artist,
        /// <summary>A radio, by its seed: "song:{id}", "album:{id}" or "artist:{id}"</summary>
        Radio,
        /// <summary>A song played on its own (from search, a genre, Liked songs...), not as part of its album</summary>
        Song
    }
}
