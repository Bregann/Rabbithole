namespace Rabbithole.Domain.DTOs.Auth.Responses
{
    public class GetCurrentUserDto
    {
        public required string Username { get; set; }
        public required bool IsAdmin { get; set; }
    }
}
