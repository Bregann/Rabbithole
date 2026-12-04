using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Playlists.Requests
{
    public class RenamePlaylistRequest
    {
        public required string PlaylistId { get; set; }

        [MaxLength(200)]
        public required string Name { get; set; }
    }
}
