using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Auth.Requests;
using Rabbithole.Domain.DTOs.Auth.Responses;
using Rabbithole.Domain.Interfaces.Api.Auth;
using Rabbithole.Domain.Results;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        public const string AccessTokenCookie = "accessToken";
        public const string RefreshTokenCookie = "refreshToken";

        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Login)]
        public async Task<ActionResult<LoginUserResponse>> LoginUser([FromBody] LoginUserRequest request)
        {
            var result = await authService.LoginUser(request);

            if (!result.Success)
            {
                return result.ToErrorResponse();
            }

            // Android and desktop keep the tokens in secure storage; the web never sees them
            if (request.IsMobile)
            {
                return Ok(result.Value);
            }

            SetAuthCookies(result.Value.AccessToken, result.Value.RefreshToken);
            return Ok();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> RefreshToken()
        {
            var refreshToken = Request.Cookies[RefreshTokenCookie];

            if (string.IsNullOrEmpty(refreshToken))
            {
                ClearAuthCookies();
                return Result.UnauthorizedFail("No refresh token provided").ToErrorResponse();
            }

            var result = await authService.RefreshToken(refreshToken);

            if (!result.Success)
            {
                ClearAuthCookies();
                return result.ToErrorResponse();
            }

            SetAuthCookies(result.Value.AccessToken, result.Value.RefreshToken);
            return Ok();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<LoginUserResponse>> RefreshAppToken([FromBody] RefreshTokenRequest request)
        {
            var result = await authService.RefreshToken(request.RefreshToken);
            return result.ToActionResult();
        }

        /// <summary>Tokens for the Android app's car service; it signs out with DeleteUserSession like any app</summary>
        [HttpPost]
        public async Task<ActionResult<LoginUserResponse>> CreateCarSession()
        {
            var result = await authService.CreateCarSession();
            return result.ToActionResult();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> DeleteUserSession([FromBody] DeleteUserSessionRequest request)
        {
            var refreshToken = request.RefreshToken ?? Request.Cookies[RefreshTokenCookie];

            if (!string.IsNullOrEmpty(refreshToken))
            {
                await authService.DeleteUserSession(refreshToken);
            }

            ClearAuthCookies();
            return Ok();
        }

        [HttpGet]
        public async Task<ActionResult<GetCurrentUserDto>> GetCurrentUser()
        {
            var result = await authService.GetCurrentUser();
            return result.ToActionResult();
        }

        // Both HttpOnly: the web app never reads them. Lax stops other sites sending them (CSRF). The web app's
        // address (rabbithole.bregan.me) is a different origin from the API's but the same site (bregan.me), so
        // Lax cookies still go with its requests and nothing needs SameSite=None
        private void SetAuthCookies(string accessToken, string refreshToken)
        {
            Response.Cookies.Append(AccessTokenCookie, accessToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddHours(1)
            });

            Response.Cookies.Append(RefreshTokenCookie, refreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/api/Auth",
                Expires = DateTimeOffset.UtcNow.AddDays(30)
            });
        }

        private void ClearAuthCookies()
        {
            Response.Cookies.Delete(AccessTokenCookie);
            Response.Cookies.Delete(RefreshTokenCookie, new CookieOptions { Path = "/api/Auth" });
        }
    }
}
