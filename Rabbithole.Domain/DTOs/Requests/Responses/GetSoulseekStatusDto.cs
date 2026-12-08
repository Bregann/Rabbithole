using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    public class GetSoulseekStatusDto
    {
        public required SoulseekState State { get; set; }

        /// <summary>The Soulseek server slskd talks to, when connected</summary>
        public string? Server { get; set; }
    }
}
