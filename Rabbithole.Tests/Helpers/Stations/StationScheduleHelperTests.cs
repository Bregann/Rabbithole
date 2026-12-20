using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Helpers.Stations;

namespace Rabbithole.Tests.Helpers.Stations
{
    [TestFixture]
    public class StationScheduleHelperTests
    {
        private readonly StationScheduleHelper _helper = new();

        private static StationSongs Station(int count, string? artist = "AC/DC feat. Someone") => new()
        {
            Name = "Rock Radio",
            Key = "genre:rock",
            Songs = [.. Enumerable.Range(0, count).Select(i => new NavidromeSong { Id = $"s-{i}", Title = $"Song {i}", Artist = artist })]
        };

        [Test]
        public void PlanBreaks_WhenOpening_ShouldStartWithTheStationsIdent()
        {
            // Act
            var slots = _helper.PlanBreaks(Station(25), true, new DateTime(2026, 12, 19, 9, 30, 0));

            // Assert
            Assert.That(slots[0].BeforeSongIndex, Is.Zero);
            Assert.That(slots[0].Segment, Is.EqualTo(StationSegment.Ident));
            Assert.That(slots[0].Subject, Is.EqualTo("genre:rock"));
            Assert.That(slots[0].SubjectName, Is.EqualTo("Rock Radio"));
            Assert.That(slots.Count(x => x.Segment == StationSegment.Ident), Is.EqualTo(1));
        }

        [Test]
        public void PlanBreaks_WhenOpening_ShouldLeaveThreeSongsAfterALateIdent()
        {
            for (var run = 0; run < 50; run++)
            {
                // Act
                var slots = _helper.PlanBreaks(Station(25), true, new DateTime(2026, 12, 19, 9, 30, 0));

                // Assert: the ident may move to before song 1 when it isn't recorded yet
                Assert.That(slots[1].BeforeSongIndex, Is.InRange(4, 6));
            }
        }

        [Test]
        public void PlanBreaks_ShouldTalkEveryThreeToFiveSongs()
        {
            for (var run = 0; run < 50; run++)
            {
                // Act
                var slots = _helper.PlanBreaks(Station(25), false, new DateTime(2026, 12, 19, 9, 30, 0));

                // Assert
                var positions = slots.Select(x => x.BeforeSongIndex).ToArray();
                Assert.That(positions[0], Is.InRange(3, 5));
                Assert.That(positions.Zip(positions.Skip(1), (a, b) => b - a), Is.All.InRange(3, 5));
                Assert.That(positions, Is.All.LessThan(25));
                Assert.That(slots.Count(x => x.Segment == StationSegment.TimeCheck), Is.LessThanOrEqualTo(1));
                Assert.That(slots.Count(x => x.Segment == StationSegment.Ident), Is.LessThanOrEqualTo(1));
            }
        }

        [Test]
        public void PlanBreaks_ShouldTalkAboutTheMainArtistOfTheRightSong()
        {
            for (var run = 0; run < 20; run++)
            {
                // Act
                var slots = _helper.PlanBreaks(Station(25), false, new DateTime(2026, 12, 19, 9, 30, 0));

                // Assert
                foreach (var slot in slots.Where(x => x.Segment is StationSegment.UpNext or StationSegment.JustPlayed))
                {
                    Assert.That(slot.Subject, Is.EqualTo("acdc"));
                    Assert.That(slot.SubjectName, Is.EqualTo("AC/DC"));
                }
            }
        }

        [Test]
        public void PlanBreaks_WhenTheArtistIsADuo_ShouldKeepTheirWholeName()
        {
            for (var run = 0; run < 20; run++)
            {
                // Act
                var slots = _helper.PlanBreaks(Station(25, "Kestrel & Vine"), false, new DateTime(2026, 12, 19, 9, 30, 0));

                // Assert
                foreach (var slot in slots.Where(x => x.Segment is StationSegment.UpNext or StationSegment.JustPlayed))
                {
                    Assert.That(slot.SubjectName, Is.EqualTo("Kestrel & Vine"));
                }
            }
        }

        [Test]
        public void PlanBreaks_WhenSongsHaveNoArtist_ShouldNeverIntroduceThem()
        {
            for (var run = 0; run < 20; run++)
            {
                // Act
                var slots = _helper.PlanBreaks(Station(25, null), false, new DateTime(2026, 12, 19, 9, 30, 0));

                // Assert
                Assert.That(slots.Select(x => x.Segment), Has.None.EqualTo(StationSegment.UpNext).And.None.EqualTo(StationSegment.JustPlayed));
            }
        }

        [TestCase(2026, 12, 19, 7, "a-weekend-early-morning")]
        [TestCase(2026, 12, 21, 10, "a-weekday-morning")]
        [TestCase(2026, 12, 21, 14, "a-weekday-afternoon")]
        [TestCase(2026, 12, 21, 19, "a-weekday-evening")]
        [TestCase(2026, 12, 21, 2, "a-weekday-late-night")]
        public void PlanBreaks_TimeChecks_ShouldGoByTheListenersTime(int year, int month, int day, int hour, string expected)
        {
            // Run until a time check comes up: they're picked at random
            for (var run = 0; run < 500; run++)
            {
                // Act
                var slot = _helper.PlanBreaks(Station(25), false, new DateTime(year, month, day, hour, 0, 0)).FirstOrDefault(x => x.Segment == StationSegment.TimeCheck);

                if (slot != null)
                {
                    // Assert
                    Assert.That(slot.Subject, Is.EqualTo(expected));
                    Assert.That(slot.SubjectName, Is.EqualTo(expected.Replace('-', ' ')));
                    return;
                }
            }

            Assert.Fail("No time check in 500 batches");
        }

        [Test]
        public void PlanBreaks_WithNoSongs_ShouldPlanNothing()
        {
            // Act
            var slots = _helper.PlanBreaks(Station(0), true, DateTime.UtcNow);

            // Assert
            Assert.That(slots, Is.Empty);
        }
    }
}
