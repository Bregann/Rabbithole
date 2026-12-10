using Microsoft.EntityFrameworkCore;
using Moq;
using Rabbithole.Domain.DTOs.Auth.Requests;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Auth;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Auth
{
    [TestFixture]
    public class AuthServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<INavidromeClient> _navidromeClient = null!;
        private Mock<IUserContextHelper> _userContextHelper = null!;
        private AuthService _authService = null!;

        protected override Task CustomSetUp()
        {
            // The JWT settings are bootstrap env vars, as in production
            Environment.SetEnvironmentVariable("JwtKey", "test-jwt-key-that-is-long-enough-for-hmac-sha256");
            Environment.SetEnvironmentVariable("JwtValidIssuer", "https://rabbithole.test");
            Environment.SetEnvironmentVariable("JwtValidAudience", "rabbithole");

            _navidromeClient = MockFactory.CreateNavidromeClient();
            _userContextHelper = MockFactory.CreateUserContextHelper();
            _authService = new AuthService(DbContext, _navidromeClient.Object, MockFactory.CreateCredentialProtector().Object, _userContextHelper.Object);
            return Task.CompletedTask;
        }

        private void AcceptPassword(string password)
        {
            _navidromeClient.Setup(x => x.Ping(It.Is<NavidromeCredentials>(c => c.Password == password))).ReturnsAsync(true);
        }

        [Test]
        public async Task LoginUser_WithValidCredentials_ShouldCreateAdminUserAndReturnTokens()
        {
            // Arrange
            AcceptPassword("secret");

            // Act
            var result = await _authService.LoginUser(new LoginUserRequest { Username = " Ben ", Password = "secret" });

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.AccessToken, Is.Not.Empty);
            Assert.That(result.Value.RefreshToken, Is.Not.Empty);

            var user = await DbContext.Users.SingleAsync();
            Assert.That(user.Username, Is.EqualTo("ben"));
            Assert.That(user.IsAdmin, Is.True);
            Assert.That(user.EncryptedPassword, Is.EqualTo("protected:secret"));
            Assert.That(await DbContext.UserRefreshTokens.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task LoginUser_WhenSecondUserSignsIn_ShouldNotBeAdmin()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedTestUser(DbContext, "first", isAdmin: true);
            AcceptPassword("secret");

            // Act
            var result = await _authService.LoginUser(new LoginUserRequest { Username = "second", Password = "secret" });

            // Assert
            Assert.That(result.Success, Is.True);
            var user = await DbContext.Users.SingleAsync(x => x.Username == "second");
            Assert.That(user.IsAdmin, Is.False);
        }

        [Test]
        public async Task LoginUser_WhenUserExists_ShouldUpdateStoredPassword()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedTestUser(DbContext, "ben");
            AcceptPassword("new-password");

            // Act
            var result = await _authService.LoginUser(new LoginUserRequest { Username = "ben", Password = "new-password" });

            // Assert
            Assert.That(result.Success, Is.True);
            DbContext.ChangeTracker.Clear();
            var user = await DbContext.Users.SingleAsync();
            Assert.That(user.EncryptedPassword, Is.EqualTo("protected:new-password"));
        }

        [Test]
        public async Task LoginUser_WhenNavidromeRejects_ShouldReturnUnauthorized()
        {
            // Arrange
            _navidromeClient.Setup(x => x.Ping(It.IsAny<NavidromeCredentials>())).ReturnsAsync(false);

            // Act
            var result = await _authService.LoginUser(new LoginUserRequest { Username = "ben", Password = "wrong" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("Invalid username or password"));
            Assert.That(await DbContext.Users.AnyAsync(), Is.False);
        }

        [Test]
        public async Task LoginUser_WithBlankUsername_ShouldReturnUnauthorizedWithoutAskingNavidrome()
        {
            // Act
            var result = await _authService.LoginUser(new LoginUserRequest { Username = "  ", Password = "secret" });

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("Invalid username or password"));
            _navidromeClient.Verify(x => x.Ping(It.IsAny<NavidromeCredentials>()), Times.Never);
        }

        [Test]
        public async Task RefreshToken_WithValidToken_ShouldRevokeItAndIssueANewOne()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            await TestDatabaseSeedHelper.SeedRefreshToken(DbContext, user.Id, "old-token", DateTime.UtcNow.AddDays(1));

            // Act
            var result = await _authService.RefreshToken("old-token");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.RefreshToken, Is.Not.EqualTo("old-token"));

            DbContext.ChangeTracker.Clear();
            var tokens = await DbContext.UserRefreshTokens.ToArrayAsync();
            Assert.That(tokens.Single(x => x.Token == "old-token").IsRevoked, Is.True);
            Assert.That(tokens.Single(x => x.Token == result.Value.RefreshToken).IsRevoked, Is.False);
        }

        [Test]
        public async Task RefreshToken_WhenTokenUnknown_ShouldReturnUnauthorized()
        {
            // Act
            var result = await _authService.RefreshToken("missing-token");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("Token not found"));
        }

        [Test]
        public async Task RefreshToken_WhenTokenRevoked_ShouldReturnUnauthorized()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            await TestDatabaseSeedHelper.SeedRefreshToken(DbContext, user.Id, "revoked-token", DateTime.UtcNow.AddDays(1), isRevoked: true);

            // Act
            var result = await _authService.RefreshToken("revoked-token");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("Refresh token has been revoked"));
        }

        [Test]
        public async Task RefreshToken_WhenTokenExpired_ShouldReturnUnauthorized()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            await TestDatabaseSeedHelper.SeedRefreshToken(DbContext, user.Id, "expired-token", DateTime.UtcNow.AddMinutes(-1));

            // Act
            var result = await _authService.RefreshToken("expired-token");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("Refresh token expired"));
        }

        [Test]
        public async Task DeleteUserSession_WithKnownToken_ShouldRevokeIt()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            await TestDatabaseSeedHelper.SeedRefreshToken(DbContext, user.Id, "session-token", DateTime.UtcNow.AddDays(1));

            // Act
            await _authService.DeleteUserSession("session-token");

            // Assert
            DbContext.ChangeTracker.Clear();
            var token = await DbContext.UserRefreshTokens.SingleAsync();
            Assert.That(token.IsRevoked, Is.True);
        }

        [Test]
        public async Task DeleteUserSession_WithUnknownToken_ShouldNotThrow()
        {
            // Act & Assert
            await Assert.DoesNotThrowAsync(() => _authService.DeleteUserSession("unknown-token"));
        }

        [Test]
        public async Task CreateCarSession_ShouldIssueASeparateTokenWithoutRevokingTheAppsToken()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "ben");
            _userContextHelper.Setup(x => x.GetUserId()).Returns(user.Id);
            _navidromeClient.Setup(x => x.Ping(It.IsAny<NavidromeCredentials>())).ReturnsAsync(true);
            var appLogin = await _authService.LoginUser(new LoginUserRequest { Username = "ben", Password = "secret" });

            // Act
            var result = await _authService.CreateCarSession();

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.AccessToken, Is.Not.Empty);
            Assert.That(result.Value.RefreshToken, Is.Not.EqualTo(appLogin.Value.RefreshToken));
            var tokens = await DbContext.UserRefreshTokens.ToArrayAsync();
            Assert.That(tokens, Has.Length.EqualTo(2));
            Assert.That(tokens.Select(x => x.IsRevoked), Is.All.False);
            Assert.That(tokens.Select(x => x.UserId), Is.All.EqualTo(user.Id));
        }

        [Test]
        public async Task CreateCarSession_ShouldIssueATokenThatRefreshes()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "ben");
            _userContextHelper.Setup(x => x.GetUserId()).Returns(user.Id);
            var carSession = await _authService.CreateCarSession();

            // Act
            var refreshed = await _authService.RefreshToken(carSession.Value.RefreshToken);

            // Assert
            Assert.That(refreshed.Success, Is.True);
        }

        [Test]
        public async Task CreateCarSession_WhenUserMissing_ShouldReturnUnauthorized()
        {
            // Arrange
            _userContextHelper.Setup(x => x.GetUserId()).Returns(999);

            // Act
            var result = await _authService.CreateCarSession();

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("User not found"));
            Assert.That(await DbContext.UserRefreshTokens.CountAsync(), Is.Zero);
        }

        [Test]
        public async Task GetCurrentUser_WhenUserExists_ShouldReturnUser()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "ben", isAdmin: true);
            _userContextHelper.Setup(x => x.GetUserId()).Returns(user.Id);

            // Act
            var result = await _authService.GetCurrentUser();

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Username, Is.EqualTo("ben"));
            Assert.That(result.Value.IsAdmin, Is.True);
        }

        [Test]
        public async Task GetCurrentUser_WhenUserMissing_ShouldReturnUnauthorized()
        {
            // Arrange
            _userContextHelper.Setup(x => x.GetUserId()).Returns(999);

            // Act
            var result = await _authService.GetCurrentUser();

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.Unauthorized));
            Assert.That(result.Error, Is.EqualTo("User not found"));
        }
    }
}
