using Microsoft.AspNetCore.DataProtection;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Auth;

namespace Rabbithole.Tests.Helpers.Auth
{
    [TestFixture]
    public class CastLinkProtectorTests
    {
        private CastLinkProtector _castLinkProtector = null!;

        private static readonly CastLink _link = new() { UserId = 7, Kind = CastLinkKind.Stream, Id = "song-1", Quality = StreamQuality.High };

        [SetUp]
        public void SetUp()
        {
            _castLinkProtector = new CastLinkProtector(new EphemeralDataProtectionProvider());
        }

        [Test]
        public void Unprotect_WhenTokenIsValid_ShouldReturnTheLink()
        {
            // Arrange
            var token = _castLinkProtector.Protect(_link, DateTimeOffset.UtcNow.AddHours(1));

            // Act
            var link = _castLinkProtector.Unprotect(token);

            // Assert
            Assert.That(link, Is.Not.Null);
            Assert.That(link!.UserId, Is.EqualTo(7));
            Assert.That(link.Kind, Is.EqualTo(CastLinkKind.Stream));
            Assert.That(link.Id, Is.EqualTo("song-1"));
            Assert.That(link.Quality, Is.EqualTo(StreamQuality.High));
        }

        [Test]
        public void Protect_ShouldNotShowTheSongOrUserInTheToken()
        {
            // Act
            var token = _castLinkProtector.Protect(_link, DateTimeOffset.UtcNow.AddHours(1));

            // Assert
            Assert.That(token, Does.Not.Contain("song-1"));
        }

        [Test]
        public void Unprotect_WhenTokenHasExpired_ShouldReturnNull()
        {
            // Arrange
            var token = _castLinkProtector.Protect(_link, DateTimeOffset.UtcNow.AddMinutes(-1));

            // Act
            var link = _castLinkProtector.Unprotect(token);

            // Assert
            Assert.That(link, Is.Null);
        }

        [Test]
        public void Unprotect_WhenTokenIsTamperedWith_ShouldReturnNull()
        {
            // Arrange
            var token = _castLinkProtector.Protect(_link, DateTimeOffset.UtcNow.AddHours(1));
            var tampered = token[..^4] + (token[^4] == 'A' ? "B" : "A") + token[^3..];

            // Act
            var link = _castLinkProtector.Unprotect(tampered);

            // Assert
            Assert.That(link, Is.Null);
        }

        [TestCase("")]
        [TestCase("not-a-token")]
        public void Unprotect_WhenTokenIsNotACastLink_ShouldReturnNull(string token)
        {
            // Act
            var link = _castLinkProtector.Unprotect(token);

            // Assert
            Assert.That(link, Is.Null);
        }

        [Test]
        public void Unprotect_WhenTokenWasMadeForAnotherPurpose_ShouldReturnNull()
        {
            // Arrange: a token from the same keys but another protector, e.g. a stored password
            var provider = new EphemeralDataProtectionProvider();
            var castLinkProtector = new CastLinkProtector(provider);
            var otherToken = new CredentialProtector(provider).Protect("my-navidrome-password");

            // Act
            var link = castLinkProtector.Unprotect(otherToken);

            // Assert
            Assert.That(link, Is.Null);
        }
    }
}
