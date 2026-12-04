using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Library
{
    public interface ILibraryBrowseService
    {
        Task<Result<GetAlbumsDto>> GetAlbums(AlbumSort sort, int offset, int size);
        Task<Result<GetAlbumDto>> GetAlbum(string albumId);
        Task<GetArtistsDto> GetArtists();
        Task<Result<GetArtistDto>> GetArtist(string artistId);
        Task<GetLikedSongsDto> GetLikedSongs();
    }
}
