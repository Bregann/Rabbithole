namespace Rabbithole.Domain.Enums
{
    /// <summary>Where a request has got to in Lidarr, read from its queue, history and files</summary>
    public enum RequestStatus
    {
        /// <summary>In Lidarr and monitored, waiting for a release to be found or chosen</summary>
        Requested,
        Downloading,
        Imported,
        Failed
    }
}
