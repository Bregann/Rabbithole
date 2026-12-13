using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Library
{
    public interface ILibraryGenresService
    {
        Task<GetGenresDto> GetGenres();
        Task<Result<GetGenreDto>> GetGenre(string genre);
        Task<Result<GetAlbumsDto>> GetGenreAlbums(string genre, int offset, int size);
        Task<Result<GetGenreSongsDto>> GetGenreSongs(string genre, int offset, int size);
        Task<Result<GetGenreShuffleDto>> GetGenreShuffle(string genre);
    }
}
