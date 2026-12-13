using Rabbithole.Domain.DTOs.Feedback.Requests;
using Rabbithole.Domain.DTOs.Feedback.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Feedback
{
    public interface IFeedbackService
    {
        Task<GetBlockedDto> GetBlocked();
        Task<Result> BlockSong(BlockSongRequest request);
        Task<Result> BlockArtist(BlockArtistRequest request);
        Task<Result> Unblock(UnblockRequest request);
    }
}
