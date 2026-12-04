using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Library
{
    public interface ILibrarySearchService
    {
        Task<Result<SearchLibraryDto>> Search(string query);
    }
}
