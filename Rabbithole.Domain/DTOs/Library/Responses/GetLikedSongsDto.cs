using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetLikedSongsDto
    {
        public SongItem[] Songs { get; set; } = [];
    }
}
