using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Requests;

namespace Rabbithole.Domain.Interfaces.Api.Requests
{
    /// <summary>Reads where requests have got to from Lidarr's albums, queue and history</summary>
    public interface IRequestStatusService
    {
        /// <summary>Each request's progress, keyed by request id</summary>
        Task<Dictionary<int, RequestProgress>> GetProgress(MusicRequest[] requests);
    }
}
