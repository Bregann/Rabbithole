using Rabbithole.Domain.DTOs.Player;

namespace Rabbithole.Domain.Interfaces.Helpers.Auth
{
    /// <summary>
    /// Signs cast links. A speaker fetches the song itself and can't send our cookie or bearer token, so the link
    /// carries a token that grants exactly one song (or cover) and expires
    /// </summary>
    public interface ICastLinkProtector
    {
        string Protect(CastLink link, DateTimeOffset expiresAt);

        /// <summary>Null when the token was tampered with, has expired or isn't a cast link</summary>
        CastLink? Unprotect(string token);
    }
}
