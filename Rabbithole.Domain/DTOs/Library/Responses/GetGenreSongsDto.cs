using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetGenreSongsDto
    {
        public SongItem[] Songs { get; set; } = [];

        /// <summary>False once the last page has been returned</summary>
        public required bool HasMore { get; set; }
    }
}
