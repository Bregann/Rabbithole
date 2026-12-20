using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Stations
{
    public interface IStationClipMediaService
    {
        /// <summary>The clip's audio, made now if it isn't ready. Another clip stands in when it can't be made</summary>
        Task<Result<StreamResult>> StreamClip(int clipId, string? range);
    }
}
