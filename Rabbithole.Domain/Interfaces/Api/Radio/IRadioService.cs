using Rabbithole.Domain.DTOs.Radio.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Radio
{
    public interface IRadioService
    {
        Task<Result<GetRadioDto>> GetSongRadio(string songId);
        Task<Result<GetRadioDto>> GetAlbumRadio(string albumId);
        Task<Result<GetRadioDto>> GetArtistRadio(string artistId);
    }
}
