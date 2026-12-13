namespace Rabbithole.Domain.Interfaces.Api.WrapUp
{
    /// <summary>
    /// Copies listens from before Rabbithole in from ListenBrainz, so the first wrap-up isn't empty. Navidrome forwards
    /// Rabbithole's scrobbles to ListenBrainz, so only listens from before the user's first Rabbithole listen are copied.
    /// </summary>
    public interface IListenImportService
    {
        /// <summary>Hangfire job: queues an import for every user who has linked ListenBrainz and not been imported yet</summary>
        Task ImportPendingListens();

        /// <summary>Hangfire job: replaces the user's copied ListenBrainz listens with a fresh copy (this year and last)</summary>
        Task ImportListens(int userId);
    }
}
