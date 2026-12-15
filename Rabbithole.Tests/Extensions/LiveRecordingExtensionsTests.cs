using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class LiveRecordingExtensionsTests
    {
        [TestCase("Song 2 (Live)")]
        [TestCase("Song 2 [Live at Wembley]")]
        [TestCase("Song 2 (Recorded Live, 1997)")]
        [TestCase("Song 2 - Live")]
        [TestCase("Song 2 – Live at the BBC")]
        [TestCase("Song 2 (live)")]
        [TestCase("Live at Leeds")]
        [TestCase("Live from Austin, TX")]
        [TestCase("Live in Berlin")]
        public void IsLiveTitle_WhenLabelledLive_ShouldReturnTrue(string title)
        {
            // Act & Assert
            Assert.That(title.IsLiveTitle(), Is.True);
        }

        [TestCase("Live Forever")]
        [TestCase("Live and Let Die")]
        [TestCase("Live Through This")]
        [TestCase("Alive")]
        [TestCase("Deliverance (Remastered)")]
        [TestCase("Olive Tree")]
        [TestCase("I Live My Life For You")]
        public void IsLiveTitle_WhenLiveIsPartOfTheName_ShouldReturnFalse(string title)
        {
            // Act & Assert
            Assert.That(title.IsLiveTitle(), Is.False);
        }

        [TestCase("Paranoid Android", "OK Computer", false)]
        [TestCase("Paranoid Android (Live)", "OK Computer", true)]
        [TestCase("Paranoid Android", "Live at the Astoria", true)]
        [TestCase("Paranoid Android", "Live", true)]
        [TestCase("Paranoid Android", null, false)]
        public void IsLiveRecording_ShouldCheckTheTitleAndTheAlbum(string title, string? album, bool expected)
        {
            // Arrange
            var song = new NavidromeSong { Id = "1", Title = title, Album = album };

            // Act & Assert
            Assert.That(song.IsLiveRecording(), Is.EqualTo(expected));
        }
    }
}
