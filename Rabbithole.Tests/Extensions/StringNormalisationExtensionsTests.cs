using Rabbithole.Domain.Extensions;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class StringNormalisationExtensionsTests
    {
        [TestCase("The Beatles", "Beatles")]
        [TestCase("Simon & Garfunkel", "Simon and Garfunkel")]
        [TestCase("Björk", "Bjork")]
        [TestCase("AC/DC", "ACDC")]
        [TestCase("  Kestrel   &  Vine ", "kestrel and vine")]
        public void NormaliseArtistName_WhenSpellingsDiffer_ShouldMatch(string a, string b)
        {
            // Act & Assert
            Assert.That(a.NormaliseArtistName(), Is.EqualTo(b.NormaliseArtistName()));
        }

        [Test]
        public void NormaliseArtistName_ForDifferentArtists_ShouldNotMatch()
        {
            // Act & Assert
            Assert.That("Air".NormaliseArtistName(), Is.Not.EqualTo("Air Supply".NormaliseArtistName()));
        }

        [TestCase("Help! - Remastered 2009", "Help!")]
        [TestCase("Northern Line - 2024 Remaster", "Northern Line")]
        [TestCase("Pollen Count (2025 Remaster)", "Pollen Count")]
        [TestCase("Quiet Engine (feat. Juno Grey)", "Quiet Engine")]
        [TestCase("Quiet Engine [ft. Juno Grey]", "Quiet Engine")]
        [TestCase("Quiet Engine feat. Juno Grey", "Quiet Engine")]
        [TestCase("Dial Tone (Single Version)", "Dial Tone")]
        [TestCase("Don’t Stop", "Dont Stop")]
        public void NormaliseTitle_WhenOnlyLabelsDiffer_ShouldMatch(string a, string b)
        {
            // Act & Assert
            Assert.That(a.NormaliseTitle(), Is.EqualTo(b.NormaliseTitle()));
        }

        [TestCase("Help! (Live)", "Help!")]
        [TestCase("Overgrown (Remix)", "Overgrown")]
        public void NormaliseTitle_ForADifferentRecording_ShouldNotMatch(string a, string b)
        {
            // Act & Assert
            Assert.That(a.NormaliseTitle(), Is.Not.EqualTo(b.NormaliseTitle()));
        }

        [TestCase("Air & Beth Hirsch", new[] { "Air", "Beth Hirsch" })]
        [TestCase("Gorillaz feat. Asha Puthli, Bobby Womack", new[] { "Gorillaz", "Asha Puthli", "Bobby Womack" })]
        [TestCase("Odessa Fox ft. Juno Grey", new[] { "Odessa Fox", "Juno Grey" })]
        [TestCase("Ada Wren", new[] { "Ada Wren" })]
        public void SplitArtistCredit_ShouldListEachArtistMainFirst(string credit, string[] expected)
        {
            // Act & Assert
            Assert.That(credit.SplitArtistCredit(), Is.EqualTo(expected));
        }

        [TestCase("AC/DC feat. Someone", "AC/DC")]
        [TestCase("Gorillaz Featuring Asha Puthli, Bobby Womack", "Gorillaz")]
        [TestCase("Odessa Fox ft. Juno Grey", "Odessa Fox")]
        [TestCase("Odessa Fox (feat. Juno Grey)", "Odessa Fox")]
        [TestCase("Simon & Garfunkel", "Simon & Garfunkel")]
        [TestCase("Crosby, Stills, Nash & Young", "Crosby, Stills, Nash & Young")]
        [TestCase("Ada Wren", "Ada Wren")]
        public void WithoutFeaturedArtists_ShouldKeepOnlyTheMainCredit(string credit, string expected)
        {
            // Act & Assert
            Assert.That(credit.WithoutFeaturedArtists(), Is.EqualTo(expected));
        }
    }
}
