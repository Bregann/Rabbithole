using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Settings.Requests
{
    public class UpdateListenBrainzUsernameRequest
    {
        /// <summary>Null or blank unlinks the account</summary>
        [MaxLength(64)]
        public string? Username { get; set; }
    }
}
