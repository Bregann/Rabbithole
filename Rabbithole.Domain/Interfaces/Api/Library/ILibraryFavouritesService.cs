using Rabbithole.Domain.DTOs.Library.Requests;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Library
{
    public interface ILibraryFavouritesService
    {
        Task<Result> SetFavourite(SetFavouriteRequest request);
    }
}
