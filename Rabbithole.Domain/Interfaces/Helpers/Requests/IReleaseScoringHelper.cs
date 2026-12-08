using Rabbithole.Domain.DTOs.Lidarr;
using Rabbithole.Domain.DTOs.Requests;

namespace Rabbithole.Domain.Interfaces.Helpers.Requests
{
    /// <summary>Judges Lidarr's interactive search results and picks the one to recommend</summary>
    public interface IReleaseScoringHelper
    {
        /// <summary>
        /// Every release scored, best first, with at most one marked recommended. Soulseek releases go first when all
        /// else is roughly equal, and last (unavailable) while Soulseek is disconnected
        /// </summary>
        ScoredRelease[] Rank(LidarrRelease[] releases, ReleaseExpectation expectation, bool soulseekAvailable);
    }
}
