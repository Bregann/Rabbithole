namespace Rabbithole.Domain.DTOs.Slskd
{
    /// <summary>slskd's connection to the Soulseek server (the server part of GET /api/v0/application)</summary>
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
