using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Home.Responses
{
    public class GetShuffleDto
    {
        public SongItem[] Songs { get; set; } = [];
    }
}
