namespace Rabbithole.Domain.DTOs.Slskd
{
    /// <summary>slskd's connection to the Soulseek server (GET /api/v0/server)</summary>
    public class SlskdServerState
    {
        public string? Address { get; set; }
        public bool IsConnected { get; set; }
        public bool IsConnecting { get; set; }
        public bool IsLoggedIn { get; set; }
        public bool IsLoggingIn { get; set; }
        public bool IsTransitioning { get; set; }
    }
}
