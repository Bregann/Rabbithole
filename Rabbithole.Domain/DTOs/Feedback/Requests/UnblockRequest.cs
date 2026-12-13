namespace Rabbithole.Domain.DTOs.Feedback.Requests
{
    public class UnblockRequest
    {
        /// <summary>The entry's id from GetBlocked</summary>
        public required int BlockedItemId { get; set; }
    }
}
