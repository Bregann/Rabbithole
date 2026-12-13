namespace Rabbithole.Domain.DTOs.Requests
{
    /// <summary>How many requests someone has left in the rolling seven days</summary>
    public class RequestAllowance
    {
        /// <summary>Null when there's no limit</summary>
        public int? WeeklyLimit { get; init; }

        public required int UsedThisWeek { get; init; }

        /// <summary>When the oldest request in the window drops out, freeing one up. Null while some are left</summary>
        public DateTime? NextFreeAt { get; init; }

        public bool HasRequestsLeft => WeeklyLimit == null || UsedThisWeek < WeeklyLimit;
    }
}
