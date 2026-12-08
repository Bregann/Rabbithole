namespace Rabbithole.Domain.DTOs.Slskd
{
    /// <summary>
    /// The part of slskd's GET /api/v0/application reply Rabbithole reads. Any API key can read it, where
    /// GET /api/v0/server turns read-only keys away.
    /// </summary>
    public class SlskdApplicationState
    {
        public SlskdServerState? Server { get; set; }
    }
}
