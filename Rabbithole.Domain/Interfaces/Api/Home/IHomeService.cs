using Rabbithole.Domain.DTOs.Home.Responses;
using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.Interfaces.Api.Home
{
    public interface IHomeService
    {
        Task<GetHomeDto> GetHome();
        Task<GetShuffleDto> GetShuffle(ShuffleSource source);
    }
}
