using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Stations
{
    /// <summary>A planned host break: what's said, about what, and before which song. Internal only</summary>
    public class StationBreakSlot
    {
        /// <summary>The index of the song the break plays before</summary>
        public required int BeforeSongIndex { get; init; }

        public required StationSegment Segment { get; init; }
        public required string Subject { get; init; }
        public required string SubjectName { get; init; }
    }
}
