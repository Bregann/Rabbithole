namespace Rabbithole.Domain.Enums
{
    /// <summary>slskd's connection to the Soulseek network</summary>
    public enum SoulseekState
    {
        /// <summary>No SlskdUrl setting, so Rabbithole can't tell</summary>
        NotConfigured,
        Connected,

        /// <summary>Connecting or logging in</summary>
        Connecting,
        Disconnected,

        /// <summary>slskd itself didn't answer</summary>
        Unreachable
    }
}
