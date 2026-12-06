using Rabbithole.Domain.Helpers.Auth;
using Rabbithole.Tests.Infrastructure;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Helpers.Auth
{
    [TestFixture]
    public class UserCredentialsHelperTests : DatabaseIntegrationTestBase
    {
        private UserCredentialsHelper _userCredentialsHelper = null!;

        protected override Task CustomSetUp()
        {
            _userCredentialsHelper = new UserCredentialsHelper(DbContext, MockFactory.CreateCredentialProtector().Object);
            return Task.CompletedTask;
        }

        [Test]
        public async Task GetCredentials_WhenUserExists_ShouldReturnTheirDecryptedCredentials()
        {
            // Arrange
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext, "ben");
            user.EncryptedPassword = "protected:navidrome-password";
            await DbContext.SaveChangesAsync();

            // Act
            var credentials = await _userCredentialsHelper.GetCredentials(user.Id);

            // Assert
            Assert.That(credentials, Is.Not.Null);
            Assert.That(credentials!.Username, Is.EqualTo("ben"));
            Assert.That(credentials.Password, Is.EqualTo("navidrome-password"));
        }

        [Test]
        public async Task GetCredentials_WhenUserMissing_ShouldReturnNull()
        {
            // Act
            var credentials = await _userCredentialsHelper.GetCredentials(999);

            // Assert
            Assert.That(credentials, Is.Null);
        }
    }
}
