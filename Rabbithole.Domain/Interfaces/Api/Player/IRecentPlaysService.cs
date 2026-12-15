using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Player
{
    public interface IRecentPlaysService
    {
        /// <summary>Records that the user started playing an album, playlist, artist, radio or song, for Home's "Recently played"</summary>
        Task<Result> RecordPlay(RecordPlayRequest request);
    }
}
