using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Stations;

namespace Rabbithole.Domain.Helpers.Stations
{
    /// <summary>
    /// Spreads the host's breaks through a batch of songs. Mostly introductions and back-announcements, then silly bits, with
    /// the odd time check and station ident (each at most once a batch). Every subject is something shared, never personal,
    /// so the lines can be reused for everyone
    /// </summary>
    public class StationScheduleHelper : IStationScheduleHelper
    {
        private static readonly (StationSegment Segment, int Weight)[] _weights =
        [
            (StationSegment.UpNext, 35),
            (StationSegment.JustPlayed, 20),
            (StationSegment.Bit, 30),
            (StationSegment.TimeCheck, 8),
            (StationSegment.Ident, 7)
        ];

        public StationBreakSlot[] PlanBreaks(StationSongs station, bool opening, DateTime localTime)
        {
            var songs = station.Songs;
            List<StationBreakSlot> slots = [];
            HashSet<StationSegment> usedOnce = [];

            if (songs.Length == 0)
            {
                return [];
            }

            if (opening)
            {
                slots.Add(Slot(0, StationSegment.Ident, station.Key, station.Name));
                usedOnce.Add(StationSegment.Ident);
            }

            // An opening ident that isn't recorded yet plays after the first song instead, so the next break waits a song longer
            var first = (opening ? 1 : 0) + SongsBetweenBreaks();

            for (var index = first; index < songs.Length; index += SongsBetweenBreaks())
            {
                var segment = PickSegment(usedOnce);
                slots.Add(segment switch
                {
                    StationSegment.Ident => Slot(index, segment, station.Key, station.Name),
                    StationSegment.UpNext => ArtistSlot(index, segment, songs[index]),
                    StationSegment.JustPlayed => ArtistSlot(index, segment, songs[index - 1]),
                    StationSegment.TimeCheck => TimeCheckSlot(index, localTime),
                    _ => BitSlot(index)
                });
            }

            return [.. slots];
        }

        // Three to five songs between breaks, like a real station: often enough to feel hosted, not so often it grates
        private static int SongsBetweenBreaks() => Random.Shared.Next(3, 6);

        private static StationSegment PickSegment(HashSet<StationSegment> usedOnce)
        {
            var choices = _weights.Where(x => !usedOnce.Contains(x.Segment)).ToArray();
            var roll = Random.Shared.Next(choices.Sum(x => x.Weight));

            foreach (var (segment, weight) in choices)
            {
                if (roll < weight)
                {
                    if (segment is StationSegment.Ident or StationSegment.TimeCheck)
                    {
                        usedOnce.Add(segment);
                    }

                    return segment;
                }

                roll -= weight;
            }

            return StationSegment.Bit;
        }

        /// <summary>
        /// About the song's artist without its guests, so "AC/DC feat. Someone" shares AC/DC's lines (but "Simon &amp; Garfunkel" stays
        /// whole). A bit when there's no artist
        /// </summary>
        private static StationBreakSlot ArtistSlot(int index, StationSegment segment, NavidromeSong song)
        {
            var artist = string.IsNullOrWhiteSpace(song.Artist) ? null : song.Artist.WithoutFeaturedArtists();

            if (artist == null)
            {
                return BitSlot(index);
            }

            var key = artist.NormaliseArtistName();
            return Slot(index, segment, key.Length > 0 ? key : artist.ToLowerInvariant(), artist);
        }

        private static StationBreakSlot TimeCheckSlot(int index, DateTime localTime)
        {
            var weekend = localTime.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var part = localTime.Hour switch
            {
                >= 5 and < 9 => "early morning",
                >= 9 and < 12 => "morning",
                >= 12 and < 17 => "afternoon",
                >= 17 and < 22 => "evening",
                _ => "late night"
            };

            var name = $"a {(weekend ? "weekend" : "weekday")} {part}";
            return Slot(index, StationSegment.TimeCheck, name.Replace(' ', '-'), name);
        }

        private static StationBreakSlot BitSlot(int index)
        {
            var themes = Enum.GetValues<StationBitTheme>();
            var theme = themes[Random.Shared.Next(themes.Length)].ToString().ToLowerInvariant();
            return Slot(index, StationSegment.Bit, theme, theme);
        }

        private static StationBreakSlot Slot(int index, StationSegment segment, string subject, string subjectName) => new()
        {
            BeforeSongIndex = index,
            Segment = segment,
            Subject = subject,
            SubjectName = subjectName
        };
    }
}
