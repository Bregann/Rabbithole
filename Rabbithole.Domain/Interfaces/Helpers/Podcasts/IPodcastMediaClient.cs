using Rabbithole.Domain.DTOs.Podcasts;

namespace Rabbithole.Domain.Interfaces.Helpers.Podcasts
{
    /// <summary>Fetches episode audio and artwork from wherever a podcast hosts them</summary>
    public interface IPodcastMediaClient
    {
        /// <summary>Null when the host says the file is gone. The Range header is passed on so seeking works</summary>
        Task<RemoteFile?> GetAudio(string url, string? range);

        /// <summary>Null when the image is missing or too big</summary>
        Task<RemoteImage?> GetImage(string url);
    }
}
