using Rabbithole.Domain.DTOs.AudioMuse;

namespace Rabbithole.Domain.Interfaces.Helpers.AudioMuse
{
    /// <summary>
    /// AudioMuse-AI, which analyses the Navidrome library and finds songs that sound alike. An unreachable server or an
    /// unexpected reply throws ExternalServiceException.
    /// </summary>
    public interface IAudioMuseClient
    {
        /// <summary>
        /// The songs that sound most like the given Navidrome song, closest first. Null when AudioMuse isn't set up
        /// (no AudioMuseUrl setting) or hasn't analysed the song yet
        /// </summary>
        Task<AudioMuseSimilarTrack[]?> GetSimilarTracks(string songId, int count);
    }
}
