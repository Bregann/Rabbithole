using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Library
{
    public interface ILibraryYearsService
    {
        Task<GetYearsDto> GetYears();

        /// <summary>Albums released from fromYear to toYear (inclusive), oldest first. One year is fromYear = toYear</summary>
        Task<Result<GetAlbumsDto>> GetYearAlbums(int fromYear, int toYear, int offset, int size);

        Task<Result<GetYearSongsDto>> GetYearSongs(int fromYear, int toYear);
    }
}
