using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Stations;
using System.Text;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Helpers.Stations
{
    /// <summary>
    /// The host's persona and what each kind of break is for. The writer only ever gets the station's name, an artist's name,
    /// the part of the day or the kind of bit: nothing about who's listening, as every line is shared by everyone
    /// </summary>
    public partial class HostPromptBuilder(IStationHostSettingsHelper settingsHelper) : IHostPromptBuilder
    {
        private const int MaxLineLength = 400;

        public HostLinePrompt Build(StationSegment segment, string subjectName, string[] earlierLines)
        {
            var user = new StringBuilder(Task(segment, subjectName));

            if (earlierLines.Length > 0)
            {
                user.Append("\n\nYou've already said these for this, so say something different:\n");

                foreach (var line in earlierLines)
                {
                    user.Append("- ").Append(line).Append('\n');
                }
            }

            return new HostLinePrompt { SystemPrompt = SystemPrompt(), UserPrompt = user.ToString().TrimEnd() };
        }

        public string? CleanLine(string? line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return null;
            }

            var cleaned = Whitespace().Replace(line, " ").Trim().Trim('"', '\u201C', '\u201D').Trim();

            // Some models start with a label ("Dougie:" or "Line:") despite being asked not to
            var hostName = settingsHelper.GetHostName();
            foreach (var label in new[] { $"{hostName}:", "Line:", "Host:" })
            {
                if (cleaned.StartsWith(label, StringComparison.OrdinalIgnoreCase))
                {
                    cleaned = cleaned[label.Length..].Trim().Trim('"').Trim();
                }
            }

            if (cleaned.Length > MaxLineLength)
            {
                // Cut at the last full sentence that fits
                var cut = cleaned[..MaxLineLength];
                var end = cut.LastIndexOfAny(['.', '!', '?']);
                cleaned = end > 0 ? cut[..(end + 1)] : cut;
            }

            return cleaned.Length == 0 ? null : cleaned;
        }

        private string SystemPrompt()
        {
            var hostName = settingsHelper.GetHostName();
            var tags = settingsHelper.VoiceTakesAudioTags()
                ? "You may add at most one voice direction in square brackets, such as [laughs], [whispers] or [sighs], where it's funny."
                : "Don't write stage directions, sound effects or anything in brackets: every word is read out.";

            return $"""
                You are {hostName}, the presenter on Rabbithole, a pretend radio station that plays a household's own music collection.
                You're funny, a bit goofy and silly: warm, daft, full of puns and tangents, never mean and never rude. Think of a
                cheerful local radio presenter who's had one too many biscuits.

                Write exactly one thing you say on air, as it should be spoken: one to three short sentences, under 45 words.
                Write only the words you say, with no name, label, quotation marks, emoji or hashtags. Use British spelling.
                {tags}
                Never make up facts about real artists or their songs (no invented history, awards, quotes or gossip): joke about
                the music, the listener's day, the station and yourself instead. Don't name songs, dates or exact times unless you're
                given them. It should still make sense if it's played again another day.
                """;
        }

        private static string Task(StationSegment segment, string subjectName) => segment switch
        {
            StationSegment.Ident => $"Say which station this is: \"{subjectName}\". A jingle-like station ident, introducing yourself if you like.",
            StationSegment.UpNext => $"Introduce the next song, which is by {subjectName}. Say it's coming up next, without naming a song.",
            StationSegment.JustPlayed => $"Back-announce the song that just finished, which was by {subjectName}, without naming the song.",
            StationSegment.TimeCheck => $"A chatty bit about it being {subjectName}, and what the listener might be up to.",
            _ => Bit(subjectName)
        };

        private static string Bit(string theme) => Enum.TryParse<StationBitTheme>(theme, true, out var parsed) ? Bit(parsed) : Bit(StationBitTheme.RabbitThought);

        private static string Bit(StationBitTheme theme) => theme switch
        {
            StationBitTheme.Weather => "A made-up, silly weather forecast for the inside of the listener's house.",
            StationBitTheme.Advert => "A short advert for a ridiculous made-up product or business. Keep it obviously fake.",
            StationBitTheme.Dedication => "Read out a made-up listener dedication, from someone with a silly name to someone else, for no good reason.",
            StationBitTheme.Traffic => "A made-up traffic and travel update about the listener's hallway, kitchen and stairs.",
            StationBitTheme.Competition => "Announce a silly competition with an impossible question and a terrible prize. Nobody can actually enter.",
            StationBitTheme.Horoscope => "Read out a daft made-up horoscope for everyone listening.",
            _ => "A silly thought about rabbits, burrows or carrots that you've had on your mind. Nothing that sounds like a real fact."
        };

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();
    }
}
