using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Playlists.Responses
{
    public class GetPlaylistsDto
    {
        public PlaylistSummaryItem[] Playlists { get; set; } = [];
    }
}
