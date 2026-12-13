using Microsoft.AspNetCore.SignalR;
using Rabbithole.Domain.Results;

namespace Rabbithole.Core.Extensions
{
    /// <summary>
    /// The hub's version of <see cref="ResultExtensions"/>. SignalR has no status codes: a failed Result becomes a
    /// HubException, whose message (the Result's user-safe error) is the only exception text sent to the client
    /// </summary>
    public static class HubResultExtensions
    {
        public static T ToHubResult<T>(this Result<T> result)
        {
            if (!result.Success)
            {
                throw new HubException(result.Error);
            }

            return result.Value!;
        }

        public static void EnsureHubSuccess(this Result result)
        {
            if (!result.Success)
            {
                throw new HubException(result.Error);
            }
        }
    }
}
