using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetGenreShuffleDto
    {
        /// <summary>A random batch from the whole genre, not just the songs the page has loaded</summary>
        public SongItem[] Songs { get; set; } = [];
    }
}
