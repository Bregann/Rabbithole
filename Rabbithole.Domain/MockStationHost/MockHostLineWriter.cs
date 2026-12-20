using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Interfaces.Helpers.Stations;

namespace Rabbithole.Domain.MockStationHost
{
    /// <summary>
    /// DEBUG-only stand-in for Claude and Gemini, used when the chosen writer's API key is empty. It picks a canned line by
    /// what's asked, so stations run with no keys and cost nothing. "decline" in the prompt declines, like a refusal
    /// </summary>
    public class MockHostLineWriter : IHostLineWriter
    {
        private static readonly string[] _lines =
        [
            "This is the bit where I'd say something clever, but the biscuits ran out. Here's more music instead!",
            "Right, I've got my headphones on backwards again. Never mind, the songs sound the same either way.",
            "Lovely stuff. If you're listening in the kitchen, put the kettle on. If you're not, go to the kitchen.",
            "Coming up next, a song so good my rabbit stopped chewing the cables. Briefly."
        ];

        public Task<string?> WriteLine(HostLinePrompt prompt)
        {
            if (prompt.UserPrompt.Contains("decline", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult<string?>(null);
            }

            var line = _lines[(int)((uint)prompt.UserPrompt.GetHashCode(StringComparison.Ordinal) % _lines.Length)];
            var quoted = prompt.UserPrompt.Split('"');

            // An ident names the station, so a mock station still sounds like itself
            return Task.FromResult<string?>(quoted.Length >= 3 ? $"You're tuned to {quoted[1]}. {line}" : line);
        }
    }
}
