namespace Rabbithole.Domain.Interfaces.Api.Stations
{
    public interface IStationClipGenerationService
    {
        /// <summary>
        /// Writes and speaks a planned clip (a background job, or when it's played before the job got to it). False when it
        /// isn't ready: someone else is making it, or it couldn't be made and was deleted
        /// </summary>
        Task<bool> GenerateClip(int clipId);
    }
}
