using Rabbithole.Domain.DTOs.Feedback;

namespace Rabbithole.Domain.Interfaces.Api.Feedback
{
    /// <summary>The signed-in user's "Not for me" list, for the features that suggest songs to leave them out</summary>
    public interface IBlocklistService
    {
        Task<Blocklist> GetBlocklist();
    }
}
