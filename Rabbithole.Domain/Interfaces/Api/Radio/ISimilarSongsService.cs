using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.Interfaces.Api.Radio
{
    public interface ISimilarSongsService
    {
        /// <summary>
        /// Songs in the library like the given one, most alike first, never the song itself: by sound from AudioMuse when
        /// it's set up and has analysed the song, otherwise Navidrome's songs by similar artists. Empty when neither knows any
        /// </summary>
        Task<NavidromeSong[]> GetSimilarSongs(string songId, int count);
    }
}
