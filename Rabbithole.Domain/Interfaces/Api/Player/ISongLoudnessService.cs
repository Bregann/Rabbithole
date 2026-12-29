namespace Rabbithole.Domain.Interfaces.Api.Player
{
    /// <summary>Finds out how loud songs are, in the background</summary>
    public interface ISongLoudnessService
    {
        /// <summary>Checks songs someone is about to hear, with that user's Navidrome account</summary>
        Task MeasureSongs(int userId, string[] songIds);

        /// <summary>Checks songs in everyone's libraries that haven't been yet, or whose file has changed, until its time is up</summary>
        Task MeasureLibrary();
    }
}
