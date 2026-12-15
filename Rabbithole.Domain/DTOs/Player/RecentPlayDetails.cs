namespace Rabbithole.Domain.DTOs.Player
{
    /// <summary>What Home shows for something played, copied in from Navidrome when it's played</summary>
    public record RecentPlayDetails(string Name, string Subtitle, string? Meta, string? CoverArtId);
}
