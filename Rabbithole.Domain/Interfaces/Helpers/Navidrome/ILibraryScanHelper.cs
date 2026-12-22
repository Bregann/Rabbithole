namespace Rabbithole.Domain.Interfaces.Helpers.Navidrome
{
    /// <summary>Gets files Rabbithole has just saved into Navidrome's library, rather than leaving them for its next scan</summary>
    public interface ILibraryScanHelper
    {
        /// <summary>
        /// Has Navidrome scan, as the given user, and waits for it to finish. Only a Navidrome admin may start a scan, so for
        /// anyone else it waits a while for one Navidrome starts itself (it watches its folders for changes).
        /// False when no scan finished in time
        /// </summary>
        Task<bool> ScanForNewFiles(int userId);
    }
}
