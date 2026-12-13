using Rabbithole.Domain.DTOs.Feedback;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class BlocklistExtensionsTests
    {
        private static Blocklist SongBlocked() => new()
        {
            SongIds = ["s-1"],
            SongKeys = [BlocklistExtensions.ToSongMatchKey("The Hollow Sound", "Copper Wire")]
        };

        private static Blocklist ArtistBlocked() => new()
        {
            ArtistIds = ["ar-1"],
            ArtistNames = ["Ada Wren".NormaliseArtistName()]
        };

        [Test]
        public void IsBlocked_WhenSongIdMatches_ShouldBeTrue()
        {
            // Act & Assert
            Assert.That(SongBlocked().IsBlocked(new NavidromeSong { Id = "s-1", Title = "Anything" }), Is.True);
        }

        [Test]
        public void IsBlocked_WhenAnotherCopyOfTheSong_ShouldBeTrue()
        {
            // Arrange
            var remaster = new NavidromeSong { Id = "s-2", Title = "Copper Wire - 2024 Remaster", Artist = "Hollow Sound" };

            // Act & Assert
            Assert.That(SongBlocked().IsBlocked(remaster), Is.True);
        }

        [Test]
        public void IsBlocked_WhenArtistIdMatches_ShouldBeTrue()
        {
            // Act & Assert
            Assert.That(ArtistBlocked().IsBlocked(new NavidromeSong { Id = "s-1", Title = "Sea Glass", ArtistId = "ar-1" }), Is.True);
        }

        [TestCase("Ada Wren")]
        [TestCase("ada wren")]
        [TestCase("Ada Wren & Kestrel")]
        [TestCase("Kestrel feat. Ada Wren")]
        public void IsArtistBlocked_WhenAnyArtistInTheCreditIsBlocked_ShouldBeTrue(string credit)
        {
            // Act & Assert
            Assert.That(ArtistBlocked().IsArtistBlocked(null, credit), Is.True);
        }

        [TestCase("Ada Wrenfield")]
        [TestCase("Kestrel")]
        [TestCase(null)]
        public void IsArtistBlocked_ForOtherArtists_ShouldBeFalse(string? credit)
        {
            // Act & Assert
            Assert.That(ArtistBlocked().IsArtistBlocked("ar-9", credit), Is.False);
        }

        [Test]
        public void IsSongBlocked_ByNameAndArtist_ShouldMatchTheSongKey()
        {
            // Act & Assert
            Assert.That(SongBlocked().IsSongBlocked("The Hollow Sound", "Copper Wire (2025 Remaster)"), Is.True);
            Assert.That(SongBlocked().IsSongBlocked("Someone Else", "Copper Wire"), Is.False);
        }

        [Test]
        public void IsBlocked_WhenBlocklistIsEmpty_ShouldBeFalse()
        {
            // Act & Assert
            Assert.That(new Blocklist().IsBlocked(new NavidromeSong { Id = "s-1", Title = "Copper Wire", Artist = "The Hollow Sound" }), Is.False);
        }
    }
}
