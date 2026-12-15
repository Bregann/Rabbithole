namespace Rabbithole.Domain.DTOs.Settings.Responses
{
    /// <summary>Settings that belong to the account and follow the user between devices</summary>
    public class GetAccountSettingsDto
    {
        public string? ListenBrainzUsername { get; set; }

        /// <summary>Radio leaves out live recordings</summary>
        public required bool RadioSkipsLiveSongs { get; set; }
    }
}
