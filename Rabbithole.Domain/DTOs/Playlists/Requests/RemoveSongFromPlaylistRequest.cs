namespace Rabbithole.Domain.DTOs.Playlists.Requests
{
    public class RemoveSongFromPlaylistRequest
    {
        public required string PlaylistId { get; set; }

        /// <summary>Position in the playlist: the same song can appear more than once</summary>
        public required int SongIndex { get; set; }
    }
}
