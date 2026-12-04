using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Library
{
    public interface ILibraryCoverArtService
    {
        Task<Result<CoverArtResult>> GetCoverArt(string coverArtId, int size);
    }
}
