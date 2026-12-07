using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class LyricsTextExtensionsTests
    {
        [Test]
        public void ParseLrc_ShouldReadTimesAndText()
        {
            // Arrange
            const string lrc = "[00:01.20] First line\n[00:05.40]Second line\n[01:02.00] Third line";

            // Act
            var lines = lrc.ParseLrc();

            // Assert
            Assert.That(lines.Select(x => x.StartMs), Is.EqualTo(new long?[] { 1200, 5400, 62000 }));
            Assert.That(lines.Select(x => x.Text), Is.EqualTo(new[] { "First line", "Second line", "Third line" }));
        }

        [TestCase("[00:01.5] a", 1500)]
        [TestCase("[00:01.50] a", 1500)]
        [TestCase("[00:01.505] a", 1505)]
        [TestCase("[00:01] a", 1000)]
        [TestCase("[00:01:50] a", 1500)]
        [TestCase("[12:00.00] a", 720000)]
        public void ParseLrc_ShouldReadEveryFractionLength(string lrc, long expectedMs)
        {
            // Act
            var lines = lrc.ParseLrc();

            // Assert
            Assert.That(lines.Single().StartMs, Is.EqualTo(expectedMs));
        }

        [Test]
        public void ParseLrc_WithSeveralTimesOnOneLine_ShouldRepeatTheLineInOrder()
        {
            // Arrange
            const string lrc = "[00:10.00][00:30.00] Chorus\n[00:20.00] Verse";

            // Act
            var lines = lrc.ParseLrc();

            // Assert
            Assert.That(lines.Select(x => x.Text), Is.EqualTo(new[] { "Chorus", "Verse", "Chorus" }));
            Assert.That(lines.Select(x => x.StartMs), Is.EqualTo(new long?[] { 10000, 20000, 30000 }));
        }

        [Test]
        public void ParseLrc_ShouldSkipTagsAndKeepBlankLinesAsGaps()
        {
            // Arrange
            const string lrc = "[ar:The Lowlands]\r\n[ti:Harbour Lights]\r\n[00:01.00] Words\r\n[00:04.00]\r\nnot a timed line\r\n";

            // Act
            var lines = lrc.ParseLrc();

            // Assert
            Assert.That(lines.Select(x => x.Text), Is.EqualTo(new[] { "Words", "" }));
        }

        [Test]
        public void ParseLrc_WithAnOffset_ShouldShowLinesSoonerAndNeverBeforeTheStart()
        {
            // Arrange
            const string lrc = "[offset:+500]\n[00:00.20] Early\n[00:02.00] Later";

            // Act
            var lines = lrc.ParseLrc();

            // Assert
            Assert.That(lines.Select(x => x.StartMs), Is.EqualTo(new long?[] { 0, 1500 }));
        }

        [Test]
        public void ParseLrc_WithNoTimes_ShouldReturnEmpty()
        {
            // Act
            var lines = "Just some words\nAnd some more".ParseLrc();

            // Assert
            Assert.That(lines, Is.Empty);
        }

        [Test]
        public void ParsePlainLyrics_ShouldKeepOneBlankLineBetweenVerses()
        {
            // Arrange
            const string text = "\n\nVerse one\r\nStill verse one\r\n\r\n\r\nVerse two\n\n";

            // Act
            var lines = text.ParsePlainLyrics();

            // Assert
            Assert.That(lines.Select(x => x.Text), Is.EqualTo(new[] { "Verse one", "Still verse one", "", "Verse two" }));
            Assert.That(lines.Select(x => x.StartMs), Is.All.Null);
        }
    }
}
