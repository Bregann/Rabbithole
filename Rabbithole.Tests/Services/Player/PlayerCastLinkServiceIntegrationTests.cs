using Microsoft.AspNetCore.DataProtection;
using Rabbithole.Domain.DTOs.Player.Requests;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Auth;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Player;
using Rabbithole.Tests.Infrastructure;
using System.Web;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.Player
{
    [TestFixture]
    public class PlayerCastLinkServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private CastLinkProtector _castLinkProtector = null!;
        private PlayerCastLinkService _playerCastLinkService = null!;

        protected override async Task CustomSetUp()
        {
            var user = await TestDatabaseSeedHelper.SeedTestUser(DbContext);
            _castLinkProtector = new CastLinkProtector(new EphemeralDataProtectionProvider());
            _playerCastLinkService = new PlayerCastLinkService(
                _castLinkProtector,
                MockFactory.CreateCurrentUserHelper(user.Id).Object,
                MockFactory.CreateRequestUrlHelper("https://rabbitholeapi.example.com").Object,
                TimeProvider.System);
        }

        private static string TokenOf(string url) => HttpUtility.ParseQueryString(new Uri(url).Query)["token"]!;

        [Test]
        public void GetCastLinks_ShouldReturnSignedLinksOnTheApisAddressInOrder()
        {
            // Arrange
            var request = new GetCastLinksRequest
            {
                Quality = StreamQuality.Medium,
                Songs = [new CastLinkSongItem { SongId = "s-1", CoverArtId = "al-1" }, new CastLinkSongItem { SongId = "s-2", CoverArtId = "al-2" }]
            };

            // Act
            var result = _playerCastLinkService.GetCastLinks(request);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Links.Select(x => x.SongId), Is.EqualTo(new[] { "s-1", "s-2" }));

            var first = result.Value.Links[0];
            Assert.That(first.StreamUrl, Does.StartWith("https://rabbitholeapi.example.com/api/Player/CastStream?token="));
            Assert.That(first.CoverArtUrl, Does.StartWith("https://rabbitholeapi.example.com/api/Player/CastCoverArt?token="));

            var stream = _castLinkProtector.Unprotect(TokenOf(first.StreamUrl));
            Assert.That(stream, Is.Not.Null);
            Assert.That(stream!.Kind, Is.EqualTo(CastLinkKind.Stream));
            Assert.That(stream.Id, Is.EqualTo("s-1"));
            Assert.That(stream.Quality, Is.EqualTo(StreamQuality.Medium));

            var cover = _castLinkProtector.Unprotect(TokenOf(first.CoverArtUrl!));
            Assert.That(cover, Is.Not.Null);
            Assert.That(cover!.Kind, Is.EqualTo(CastLinkKind.CoverArt));
            Assert.That(cover.Id, Is.EqualTo("al-1"));
        }

        [Test]
        public void GetCastLinks_ShouldSignTheLinksForTheSignedInUser()
        {
            // Arrange
            var service = new PlayerCastLinkService(_castLinkProtector, MockFactory.CreateCurrentUserHelper(42).Object, MockFactory.CreateRequestUrlHelper().Object, TimeProvider.System);
            var request = new GetCastLinksRequest { Quality = StreamQuality.High, Songs = [new CastLinkSongItem { SongId = "s-1" }] };

            // Act
            var result = service.GetCastLinks(request);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(_castLinkProtector.Unprotect(TokenOf(result.Value.Links[0].StreamUrl))!.UserId, Is.EqualTo(42));
        }

        [Test]
        public void GetCastLinks_ShouldExpireAfterTheLinkLifetime()
        {
            // Arrange
            var request = new GetCastLinksRequest { Quality = StreamQuality.High, Songs = [new CastLinkSongItem { SongId = "s-1" }] };
            var before = DateTime.UtcNow;

            // Act
            var result = _playerCastLinkService.GetCastLinks(request);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ExpiresAt, Is.EqualTo(before + PlayerCastLinkService.LinkLifetime).Within(TimeSpan.FromMinutes(1)));
            Assert.That(result.Value.ExpiresAt.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [TestCase(null)]
        [TestCase("")]
        public void GetCastLinks_WhenSongHasNoCover_ShouldReturnNoCoverLink(string? coverArtId)
        {
            // Arrange
            var request = new GetCastLinksRequest { Quality = StreamQuality.High, Songs = [new CastLinkSongItem { SongId = "s-1", CoverArtId = coverArtId }] };

            // Act
            var result = _playerCastLinkService.GetCastLinks(request);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Links[0].CoverArtUrl, Is.Null);
        }

        [TestCase(0)]
        [TestCase(PlayerCastLinkService.MaxSongs + 1)]
        public void GetCastLinks_WhenSongCountOutOfRange_ShouldReturnBadRequest(int count)
        {
            // Arrange
            var request = new GetCastLinksRequest
            {
                Quality = StreamQuality.High,
                Songs = Enumerable.Range(0, count).Select(x => new CastLinkSongItem { SongId = $"s-{x}" }).ToArray()
            };

            // Act
            var result = _playerCastLinkService.GetCastLinks(request);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo($"Choose between 1 and {PlayerCastLinkService.MaxSongs} songs to cast"));
        }

        [Test]
        public void GetCastLinks_WhenASongHasNoId_ShouldReturnBadRequest()
        {
            // Arrange
            var request = new GetCastLinksRequest { Quality = StreamQuality.High, Songs = [new CastLinkSongItem { SongId = "s-1" }, new CastLinkSongItem { SongId = " " }] };

            // Act
            var result = _playerCastLinkService.GetCastLinks(request);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("Every song needs an id"));
        }
    }
}
