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

        /// <summary>
        /// A second sign-in for the signed-in user, for the Android app's car service. It has its own refresh token, so
        /// the service and the app can each rotate theirs without signing the other out
        /// </summary>
        Task<Result<LoginUserResponse>> CreateCarSession();
        Task<Result<GetCurrentUserDto>> GetCurrentUser();
    }
}
