namespace Rabbithole.Domain.Enums
{
    /// <summary>How much of an album Lidarr has on disk, as on Lidarr's own artist page</summary>
    public enum RequestableAlbumState
    {
        /// <summary>No files yet</summary>
        Missing,

        /// <summary>Some of its tracks</summary>
        Partial,

        /// <summary>In Lidarr's download queue</summary>
        Downloading,

        /// <summary>Every track on the edition Lidarr monitors</summary>
        Complete
    }
}
