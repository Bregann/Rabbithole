namespace Rabbithole.Domain.DTOs.Auth.Requests
{
    public class DeleteUserSessionRequest
    {
        /// <summary>Sent by Android and desktop; the web's refresh token comes from its cookie</summary>
        public string? RefreshToken { get; set; }
    }
}
