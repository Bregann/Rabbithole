using Rabbithole.Domain.DTOs.Auth.Requests;
using Rabbithole.Domain.DTOs.Auth.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Auth
{
    public interface IAuthService
    {
        Task<Result<LoginUserResponse>> LoginUser(LoginUserRequest request);
        Task<Result<LoginUserResponse>> RefreshToken(string refreshToken);
        Task DeleteUserSession(string refreshToken);
        Task<Result<GetCurrentUserDto>> GetCurrentUser();
    }
}
