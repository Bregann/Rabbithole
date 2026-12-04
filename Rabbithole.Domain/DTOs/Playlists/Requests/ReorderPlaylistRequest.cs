namespace Rabbithole.Domain.DTOs.Playlists.Requests
{
    public class ReorderPlaylistRequest
    {
        public required string PlaylistId { get; set; }

        /// <summary>Every song in the playlist, in the new order</summary>
        public string[] SongIds { get; set; } = [];
    }
}
