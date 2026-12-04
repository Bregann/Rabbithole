using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.DTOs.Player.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Player
{
    public interface IPlayQueueService
    {
        Task<GetPlayQueueDto> GetPlayQueue();
        Task<Result> SavePlayQueue(SavePlayQueueRequest request);
    }
}
