namespace Rabbithole.Domain.DTOs.Settings.Requests
{
    public class UpdateRadioSettingsRequest
    {
        /// <summary>Leave out live recordings</summary>
        public required bool SkipLiveSongs { get; set; }
    }
}
