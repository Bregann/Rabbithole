using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Auth.Requests
{
    public class LoginUserRequest
    {
        [MaxLength(200)]
        public required string Username { get; set; }

        [MaxLength(200)]
        public required string Password { get; set; }

        /// <summary>Android and desktop get the tokens in the body; the web gets HttpOnly cookies</summary>
        public bool IsMobile { get; set; }
    }
}
