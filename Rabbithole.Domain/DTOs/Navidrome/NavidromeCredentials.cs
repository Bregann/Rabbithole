namespace Rabbithole.Domain.DTOs.Navidrome
{
    /// <summary>
    /// A Navidrome account's username and plain password. Only ever held in memory for the length of a request;
    /// the stored copy is encrypted (see ICredentialProtector).
    /// </summary>
    public class NavidromeCredentials
    {
        public required string Username { get; init; }
        public required string Password { get; init; }
    }
}
