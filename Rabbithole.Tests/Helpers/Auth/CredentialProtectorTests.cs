using Microsoft.AspNetCore.DataProtection;
using Rabbithole.Domain.Helpers.Auth;
using System.Security.Cryptography;

namespace Rabbithole.Tests.Helpers.Auth
{
    [TestFixture]
    public class CredentialProtectorTests
    {
        private CredentialProtector _credentialProtector = null!;

        [SetUp]
        public void SetUp()
        {
            _credentialProtector = new CredentialProtector(new EphemeralDataProtectionProvider());
        }

        [Test]
        public void Protect_ShouldNotStoreThePasswordInPlainText()
        {
            // Act
            var encrypted = _credentialProtector.Protect("my-navidrome-password");

            // Assert
            Assert.That(encrypted, Does.Not.Contain("my-navidrome-password"));
        }

        [Test]
        public void Unprotect_ShouldReturnTheOriginalPassword()
        {
            // Arrange
            var encrypted = _credentialProtector.Protect("my-navidrome-password");

            // Act
            var password = _credentialProtector.Unprotect(encrypted);

            // Assert
            Assert.That(password, Is.EqualTo("my-navidrome-password"));
        }

        [Test]
        public void Unprotect_WhenTampered_ShouldThrow()
        {
            // Arrange
            var encrypted = _credentialProtector.Protect("my-navidrome-password");

            // Act & Assert
            Assert.That(() => _credentialProtector.Unprotect(encrypted[..^4] + "AAAA"), Throws.InstanceOf<CryptographicException>());
        }
    }
}
