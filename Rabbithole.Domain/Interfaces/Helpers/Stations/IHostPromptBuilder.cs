using Rabbithole.Domain.DTOs.Stations;
using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.Interfaces.Helpers.Stations
{
    public interface IHostPromptBuilder
    {
        /// <param name="earlierLines">Lines already written for the same thing, so the new one isn't a repeat</param>
        HostLinePrompt Build(StationSegment segment, string subjectName, string[] earlierLines);

        /// <summary>Tidies what the writer sent back into something to speak: one paragraph, no quotes or labels. Null when nothing's left</summary>
        string? CleanLine(string? line);
    }
}
