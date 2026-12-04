using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Playlists.Requests
{
    public class CreatePlaylistRequest
    {
        [MaxLength(200)]
        public required string Name { get; set; }

        public string[] SongIds { get; set; } = [];
    }
}
