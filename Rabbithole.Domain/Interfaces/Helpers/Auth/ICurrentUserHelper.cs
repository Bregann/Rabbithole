using Rabbithole.Domain.DTOs.Navidrome;

namespace Rabbithole.Domain.Interfaces.Helpers.Auth
{
    /// <summary>The signed-in user's id and decrypted Navidrome credentials, looked up once per request</summary>
    public interface ICurrentUserHelper
    {
        int UserId { get; }
        Task<NavidromeCredentials> GetCredentials();
    }
}
