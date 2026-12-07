using Rabbithole.Domain.DTOs.ListenBrainz;
using Rabbithole.Domain.Extensions;
using System.Text.Json;

namespace Rabbithole.Tests.Extensions
{
    [TestFixture]
    public class ListenBrainzMappingExtensionsTests
    {
        private static ListenBrainzPlaylist CreatePlaylist(string title, string? createdFor, string? kind, string? annotation = null) => new()
        {
            Title = title,
            Annotation = annotation,
            Date = new DateTime(2026, 11, 29, 18, 1, 56, DateTimeKind.Utc),
            Identifier = "https://listenbrainz.org/playlist/09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae",
            Extension = new ListenBrainzPlaylistExtensions
            {
                Playlist = new ListenBrainzPlaylistExtension
                {
                    CreatedFor = createdFor,
                    AdditionalMetadata = new ListenBrainzPlaylistMetadata { AlgorithmMetadata = new ListenBrainzAlgorithmMetadata { SourcePatch = kind } }
                }
            }
        };

        [Test]
        public void ToMadeForYouPlaylistItem_ShouldShortenTheNameAndFlattenTheDescription()
        {
            // Arrange
            var playlist = CreatePlaylist("Weekly Exploration for Ben, week of 2026-11-30 Mon", "ben", "weekly-exploration",
                "<p>Helps you discover new music! \n    It&#39;s updated   every Monday.</p>\n");

            // Act
            var item = playlist.ToMadeForYouPlaylistItem();

            // Assert
            Assert.That(item.Id, Is.EqualTo("09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae"));
            Assert.That(item.Name, Is.EqualTo("Weekly Exploration"));
            Assert.That(item.Kind, Is.EqualTo("weekly-exploration"));
            Assert.That(item.Description, Is.EqualTo("Helps you discover new music! It's updated every Monday."));
            Assert.That(item.CreatedAt, Is.EqualTo(new DateTime(2026, 11, 29, 18, 1, 56, DateTimeKind.Utc)));
        }

        [Test]
        public void ToMadeForYouPlaylistItem_WithoutGeneratorDetails_ShouldKeepTitleAndUseIdAsKind()
        {
            // Arrange
            var playlist = CreatePlaylist("Road trip", null, null);

            // Act
            var item = playlist.ToMadeForYouPlaylistItem();

            // Assert
            Assert.That(item.Name, Is.EqualTo("Road trip"));
            Assert.That(item.Kind, Is.EqualTo("09cd0ad2-b87e-4dab-a4e9-f73ca97c39ae"));
            Assert.That(item.Description, Is.Null);
        }

        [Test]
        public void ToSongMatchQuery_ShouldUseTheCreditedArtistsAndRecordingId()
        {
            // Arrange
            var track = new ListenBrainzTrack
            {
                Title = "You Make It Easy",
                Creator = "Air & Beth Hirsch",
                Identifier = JsonSerializer.SerializeToElement(new[] { "https://musicbrainz.org/recording/579dac4e-abc2-4ffb-b85a-4c22f4f7ac47" }),
                Extension = new ListenBrainzTrackExtensions
                {
                    Track = new ListenBrainzTrackExtension
                    {
                        AdditionalMetadata = new ListenBrainzTrackMetadata
                        {
                            Artists = [new ListenBrainzArtistCredit { ArtistCreditName = "Air" }, new ListenBrainzArtistCredit { ArtistCreditName = "Beth Hirsch" }]
                        }
                    }
                }
            };

            // Act
            var query = track.ToSongMatchQuery();

            // Assert
            Assert.That(query.Title, Is.EqualTo("You Make It Easy"));
            Assert.That(query.ArtistCredit, Is.EqualTo("Air & Beth Hirsch"));
            Assert.That(query.ArtistNames, Is.EqualTo(new[] { "Air", "Beth Hirsch" }));
            Assert.That(query.RecordingMbid, Is.EqualTo("579dac4e-abc2-4ffb-b85a-4c22f4f7ac47"));
        }

        [Test]
        public void ToSongMatchQuery_WithoutCredits_ShouldSplitTheCreatorAndReadAStringIdentifier()
        {
            // Arrange
            var track = new ListenBrainzTrack
            {
                Title = "Glasshouse",
                Creator = "Odessa Fox feat. Juno Grey",
                Identifier = JsonSerializer.SerializeToElement("https://musicbrainz.org/recording/e90c1bf2-5c89-46f1-9f86-bcd5782bd35c")
            };

            // Act
            var query = track.ToSongMatchQuery();

            // Assert
            Assert.That(query.ArtistNames, Is.EqualTo(new[] { "Odessa Fox", "Juno Grey" }));
            Assert.That(query.RecordingMbid, Is.EqualTo("e90c1bf2-5c89-46f1-9f86-bcd5782bd35c"));
        }

        [Test]
        public void GetCoverUrl_ShouldPointAtTheCoverArtArchiveOrBeNull()
        {
            // Arrange
            var withCover = new ListenBrainzTrack
            {
                Extension = new ListenBrainzTrackExtensions
                {
                    Track = new ListenBrainzTrackExtension
                    {
                        AdditionalMetadata = new ListenBrainzTrackMetadata { CaaId = 1257682386, CaaReleaseMbid = "4c55906c-349b-362d-922e-956762912b42" }
                    }
                }
            };

            // Act & Assert
            Assert.That(withCover.GetCoverUrl(), Is.EqualTo("https://coverartarchive.org/release/4c55906c-349b-362d-922e-956762912b42/1257682386-250.jpg"));
            Assert.That(new ListenBrainzTrack().GetCoverUrl(), Is.Null);
        }
    }
}
