namespace Rabbithole.Domain.Enums
{
    /// <summary>What the station host says in a break between songs</summary>
    public enum StationSegment
    {
        /// <summary>"You're listening to Rock Radio"</summary>
        Ident,

        /// <summary>"Coming up, some AC/DC"</summary>
        UpNext,

        /// <summary>"That was AC/DC"</summary>
        JustPlayed,

        /// <summary>A word about the time of day</summary>
        TimeCheck,

        /// <summary>Silly bits: a made-up weather report, advert, dedication and so on</summary>
        Bit
    }
}
