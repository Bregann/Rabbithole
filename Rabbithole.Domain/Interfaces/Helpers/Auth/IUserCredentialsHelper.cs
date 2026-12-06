using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.Interfaces.Helpers.Auth
{
    /// <summary>
    /// Any user's decrypted Navidrome credentials, by id. For requests with no signed-in user (a speaker playing a
    /// cast link); signed-in requests use ICurrentUserHelper
    /// </summary>
    public interface IUserCredentialsHelper
    {
        /// <summary>Null when the user no longer exists</summary>
        Task<NavidromeCredentials?> GetCredentials(int userId);
    }
}
