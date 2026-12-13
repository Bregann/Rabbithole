namespace Rabbithole.Domain.DTOs.WrapUp.Requests
{
    public class SaveWrapUpPlaylistRequest
    {
        public required int Year { get; set; }

        /// <summary>The listener's IANA time zone ("Europe/London"), so the year starts at their midnight</summary>
        public string? TimeZone { get; set; }
    }
}
