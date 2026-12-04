using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Player
{
    public interface IPlayerScrobbleService
    {
        Task<Result> Scrobble(ScrobbleRequest request);
        Task<Result> RecordPlaylistPlay(RecordPlaylistPlayRequest request);
    }
}
