namespace Rabbithole.Domain.Enums
{
    /// <summary>Where a listen in the history came from</summary>
    public enum ListenSource
    {
        /// <summary>Played in Rabbithole</summary>
        Rabbithole = 0,

        /// <summary>Copied from the user's ListenBrainz history, from before they started listening in Rabbithole</summary>
        ListenBrainz = 1
    }
}
