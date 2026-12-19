using Rabbithole.Domain.DTOs.Stations;

namespace Rabbithole.Domain.Interfaces.Helpers.Stations
{
    /// <summary>
    /// Writes one of the station host's lines: Claude or Gemini, picked by the StationHostWriter setting. Null when the model
    /// declines; an unreachable service or a missing key throws ExternalServiceException
    /// </summary>
    public interface IHostLineWriter
    {
        Task<string?> WriteLine(HostLinePrompt prompt);
    }
}
