namespace Rabbithole.Domain.DTOs.Discord.Responses
{
    public class GetPresenceCoverDto
    {
        /// <summary>A short link Discord can fetch the cover from with no sign-in</summary>
        public required string CoverArtUrl { get; set; }
    }
}
