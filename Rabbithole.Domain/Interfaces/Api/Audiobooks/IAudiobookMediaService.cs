using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Audiobooks
{
    /// <summary>Audiobook audio and covers, for the Player and Library endpoints songs use</summary>
    public interface IAudiobookMediaService
    {
        Task<Result<StreamResult>> StreamPart(int audiobookFileId, string? range);
        Task<Result<CoverArtResult>> GetCover(int audiobookId, int size);
    }
}
