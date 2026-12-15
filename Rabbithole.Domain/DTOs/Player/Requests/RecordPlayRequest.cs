using Rabbithole.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Player.Requests
{
    public class RecordPlayRequest
    {
        public required RecentlyPlayedKind Kind { get; set; }

        /// <summary>The album, playlist, artist or song id; for a radio, its seed ("song:{id}", "album:{id}", "artist:{id}")</summary>
        [MaxLength(128)]
        public required string Id { get; set; }
    }
}
