using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Player
{
    public interface IPlayerStreamService
    {
        Task<Result<StreamResult>> Stream(string songId, StreamQuality quality, string? range);
    }
}
