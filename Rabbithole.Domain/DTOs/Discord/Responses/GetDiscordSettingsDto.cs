namespace Rabbithole.Domain.DTOs.Discord.Responses
{
    public class GetDiscordSettingsDto
    {
        /// <summary>The Discord application to show what's playing as. Null when the server hasn't set one up</summary>
        public string? ClientId { get; set; }
    }
}
