namespace Rabbithole.Domain.Interfaces.Helpers.Loudness
{
    /// <summary>
    /// Keeps measuring songs on demand in check: players ask again every few seconds until a song is known, which mustn't
    /// queue it again each time, and only a couple are measured at once however many people are listening
    /// </summary>
    public interface ILoudnessQueueHelper
    {
        /// <summary>The songs not already waiting to be measured. They count as waiting from now on</summary>
        string[] Claim(string[] songIds);

        /// <summary>The song has been dealt with (or couldn't be), so it can be claimed again</summary>
        void Release(string songId);

        /// <summary>Waits for a turn, then does the work</summary>
        Task Run(Func<Task> work);
    }
}
