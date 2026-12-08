using Moq;
using Rabbithole.Domain.Helpers.Discord;

namespace Rabbithole.Tests.Helpers.Discord
{
    [TestFixture]
    public class PresenceCoverStoreTests
    {
        private DateTimeOffset _now;
        private PresenceCoverStore _presenceCoverStore = null!;

        [SetUp]
        public void SetUp()
        {
            _now = new DateTimeOffset(2026, 12, 7, 20, 0, 0, TimeSpan.Zero);
            var timeProvider = new Mock<TimeProvider>();
            timeProvider.Setup(x => x.GetUtcNow()).Returns(() => _now);
            _presenceCoverStore = new PresenceCoverStore(timeProvider.Object);
        }

        [Test]
        public void Add_ShouldReturnAShortCodeForTheUsersCover()
        {
            // Act
            var code = _presenceCoverStore.Add(1, "al-1");

            // Assert
            Assert.That(code, Has.Length.EqualTo(16));
            Assert.That(code, Does.Match("^[A-Za-z0-9_-]+$"));

            var cover = _presenceCoverStore.Get(code);
            Assert.That(cover, Is.Not.Null);
            Assert.That(cover!.UserId, Is.EqualTo(1));
            Assert.That(cover.CoverArtId, Is.EqualTo("al-1"));
            Assert.That(cover.ExpiresAt, Is.EqualTo(_now + PresenceCoverStore.CoverLifetime));
        }

        [Test]
        public void Add_WhenTheSameCoverAgain_ShouldReturnTheSameCodeAndKeepItLonger()
        {
            // Arrange
            var code = _presenceCoverStore.Add(1, "al-1");
            _now = _now.AddHours(20);

            // Act
            var again = _presenceCoverStore.Add(1, "al-1");
            _now = _now.AddHours(20);

            // Assert
            Assert.That(again, Is.EqualTo(code));
            Assert.That(_presenceCoverStore.Get(code), Is.Not.Null);
        }

        [Test]
        public void Add_WhenAnotherUserOrCover_ShouldReturnAnotherCode()
        {
            // Act
            var code = _presenceCoverStore.Add(1, "al-1");
            var otherUser = _presenceCoverStore.Add(2, "al-1");
            var otherCover = _presenceCoverStore.Add(1, "al-2");

            // Assert
            Assert.That(new[] { code, otherUser, otherCover }, Is.Unique);
            Assert.That(_presenceCoverStore.Get(otherUser)!.UserId, Is.EqualTo(2));
            Assert.That(_presenceCoverStore.Get(otherCover)!.CoverArtId, Is.EqualTo("al-2"));
        }

        [Test]
        public void Add_WhenTheOldCodeExpired_ShouldReturnANewCode()
        {
            // Arrange
            var code = _presenceCoverStore.Add(1, "al-1");
            _now = _now.AddHours(25);

            // Act
            var again = _presenceCoverStore.Add(1, "al-1");

            // Assert
            Assert.That(again, Is.Not.EqualTo(code));
            Assert.That(_presenceCoverStore.Get(code), Is.Null);
            Assert.That(_presenceCoverStore.Get(again), Is.Not.Null);
        }

        [Test]
        public void Get_WhenExpired_ShouldReturnNull()
        {
            // Arrange
            var code = _presenceCoverStore.Add(1, "al-1");
            _now = _now.AddHours(24);

            // Act
            var cover = _presenceCoverStore.Get(code);

            // Assert
            Assert.That(cover, Is.Null);
        }

        [Test]
        public void Get_WhenCodeUnknown_ShouldReturnNull()
        {
            // Act
            var cover = _presenceCoverStore.Get("not-a-real-code");

            // Assert
            Assert.That(cover, Is.Null);
        }
    }
}
