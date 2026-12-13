using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Playlists.Responses
{
    public class GetPlaylistSuggestionsDto
    {
        /// <summary>Songs from the library that sound like the playlist and aren't in it, best fit first</summary>
        public SongItem[] Songs { get; set; } = [];
    }
}
