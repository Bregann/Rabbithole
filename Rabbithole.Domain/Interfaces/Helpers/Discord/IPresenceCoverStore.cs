using Rabbithole.Domain.DTOs.Discord;

namespace Rabbithole.Domain.Interfaces.Helpers.Discord
{
    /// <summary>
    /// Short codes for the covers shown on Discord. Discord fetches the cover itself, with no sign-in, and only takes short
    /// image links, so a signed cast link (a few hundred characters) won't do: the link carries a random code kept here instead
    /// </summary>
    public interface IPresenceCoverStore
    {
        /// <summary>A code for the user's cover; the same one again while it lasts, so a song played twice keeps its link</summary>
        string Add(int userId, string coverArtId);

        /// <summary>Null when the code is unknown or has expired</summary>
        PresenceCover? Get(string code);
    }
}
