using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Auth.Requests;
using Rabbithole.Domain.DTOs.Auth.Responses;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Api.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Serilog;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Rabbithole.Domain.Services.Auth
{
    /// <summary>
    /// Signs people in with their Navidrome account. There's no separate registration: a successful Navidrome
    /// ping creates (or updates) the local user and stores the password encrypted for later Subsonic calls.
    /// </summary>
    public class AuthService(AppDbContext context, INavidromeClient navidromeClient, ICredentialProtector credentialProtector, IUserContextHelper userContextHelper) : IAuthService
    {
        public async Task<Result<LoginUserResponse>> LoginUser(LoginUserRequest request)
        {
            var username = request.Username.ToLower().Trim();
            Log.Information($"[Auth] Logging in {username}");

            var credentials = new NavidromeCredentials { Username = username, Password = request.Password };

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(request.Password) || !await navidromeClient.Ping(credentials))
            {
                Log.Information($"[Auth] Navidrome rejected {username}");
                return Result.UnauthorizedFail<LoginUserResponse>("Invalid username or password");
            }

            var user = await context.Users.FirstOrDefaultAsync(u => u.Username == username);
            var now = DateTime.UtcNow;

            if (user == null)
            {
                user = new User
                {
                    Username = username,
                    EncryptedPassword = credentialProtector.Protect(request.Password),
                    // The first person to sign in looks after the server
                    IsAdmin = !await context.Users.AnyAsync(),
                    CreatedAt = now,
                    LastLoginAt = now
                };

                context.Users.Add(user);
                Log.Information($"[Auth] Created user {username}");
            }
            else
            {
                // The Navidrome password may have changed since the last sign-in
                user.EncryptedPassword = credentialProtector.Protect(request.Password);
                user.LastLoginAt = now;
            }

            await context.SaveChangesAsync();

            var refreshToken = GenerateRefreshToken();
            await SaveRefreshToken(refreshToken, user.Id);

            Log.Information($"[Auth] {username} logged in");

            return Result.Ok(new LoginUserResponse
            {
                AccessToken = GenerateJwtToken(user),
                RefreshToken = refreshToken
            });
        }

        public async Task<Result<LoginUserResponse>> RefreshToken(string userRefreshToken)
        {
            // Never log the raw token - it is a credential
            var tokenFingerprint = Fingerprint(userRefreshToken);
            var refreshToken = await context.UserRefreshTokens.FirstOrDefaultAsync(t => t.Token == userRefreshToken);

            if (refreshToken == null)
            {
                Log.Warning($"[Auth] Refresh rejected: token {tokenFingerprint} not found");
                return Result.UnauthorizedFail<LoginUserResponse>("Token not found");
            }

            if (refreshToken.IsRevoked)
            {
                Log.Warning($"[Auth] Refresh rejected: token {tokenFingerprint} already revoked for user {refreshToken.UserId}");
                return Result.UnauthorizedFail<LoginUserResponse>("Refresh token has been revoked");
            }

            if (refreshToken.ExpiresAt < DateTime.UtcNow)
            {
                Log.Warning($"[Auth] Refresh rejected: token {tokenFingerprint} expired for user {refreshToken.UserId}");
                return Result.UnauthorizedFail<LoginUserResponse>("Refresh token expired");
            }

            var user = refreshToken.User;
            var newRefreshToken = GenerateRefreshToken();

            // Revoking the old token and issuing the new one must be atomic, otherwise a failure
            // between the two saves leaves the user holding a revoked token with no replacement
            await using var transaction = await context.Database.BeginTransactionAsync();

            refreshToken.IsRevoked = true;
            context.UserRefreshTokens.Add(new UserRefreshToken
            {
                Token = newRefreshToken,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(30)
            });

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information($"[Auth] User {user.Id} rotated {tokenFingerprint} -> {Fingerprint(newRefreshToken)}");

            return Result.Ok(new LoginUserResponse
            {
                AccessToken = GenerateJwtToken(user),
                RefreshToken = newRefreshToken
            });
        }

        public async Task DeleteUserSession(string userRefreshToken)
        {
            // Signing out with an unknown token is not an error, the client forgets its tokens either way
            var revoked = await context.UserRefreshTokens
                .Where(t => t.Token == userRefreshToken)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.IsRevoked, true));

            if (revoked > 0)
            {
                Log.Information($"[Auth] Session {Fingerprint(userRefreshToken)} signed out");
            }
        }

        public async Task<Result<LoginUserResponse>> CreateCarSession()
        {
            var userId = userContextHelper.GetUserId();
            var user = await context.Users.FirstOrDefaultAsync(x => x.Id == userId);

            if (user == null)
            {
                return Result.UnauthorizedFail<LoginUserResponse>("User not found");
            }

            // A token family of its own: the car service rotates it on its own schedule, so it never revokes the app's
            var refreshToken = GenerateRefreshToken();
            await SaveRefreshToken(refreshToken, user.Id);

            Log.Information($"[Auth] {user.Username} linked Android Auto ({Fingerprint(refreshToken)})");

            return Result.Ok(new LoginUserResponse
            {
                AccessToken = GenerateJwtToken(user),
                RefreshToken = refreshToken
            });
        }

        public async Task<Result<GetCurrentUserDto>> GetCurrentUser()
        {
            var userId = userContextHelper.GetUserId();
            var user = await context.Users
                .Where(x => x.Id == userId)
                .Select(x => new GetCurrentUserDto { Username = x.Username, IsAdmin = x.IsAdmin })
                .FirstOrDefaultAsync();

            return user == null ? Result.UnauthorizedFail<GetCurrentUserDto>("User not found") : Result.Ok(user);
        }

        private static string GenerateJwtToken(User user)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("JwtKey")!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: Environment.GetEnvironmentVariable("JwtValidIssuer"),
                audience: Environment.GetEnvironmentVariable("JwtValidAudience"),
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string GenerateRefreshToken()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(128));
        }

        /// <summary>
        /// Short identifier for correlating a token in the logs without writing the credential itself to disk.
        /// </summary>
        private static string Fingerprint(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return "none";
            }

            return token.Length <= 10
                ? $"(len {token.Length})"
                : $"{token[..6]}...{token[^4..]} (len {token.Length})";
        }

        private async Task SaveRefreshToken(string token, int userId)
        {
            context.UserRefreshTokens.Add(new UserRefreshToken
            {
                Token = token,
                UserId = userId,
                ExpiresAt = DateTime.UtcNow.AddDays(30)
            });

            await context.SaveChangesAsync();
        }
    }
}
