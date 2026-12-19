using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Stations.Requests
{
    public class GetStationRequest
    {
        public required StationKind Kind { get; set; }

        /// <summary>The playlist id, the genre, or the decade's first year (1990). Not used for the library</summary>
        public string? Id { get; set; }

        /// <summary>True when tuning in, so the host opens with the station's name; false when the app asks for more</summary>
        public bool Opening { get; set; }

        /// <summary>The device's IANA time zone, so the host knows whether it's morning</summary>
        public string? TimeZone { get; set; }
    }
}
