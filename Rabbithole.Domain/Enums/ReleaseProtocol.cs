namespace Rabbithole.Domain.Enums
{
    /// <summary>How a release found by Lidarr's interactive search would be downloaded</summary>
    public enum ReleaseProtocol
    {
        Soulseek,
        Torrent,
        Usenet,
        Other
    }
}
