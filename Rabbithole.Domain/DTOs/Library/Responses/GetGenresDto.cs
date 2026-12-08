namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetGenresDto
    {
        /// <summary>Biggest first</summary>
        public GenreItem[] Genres { get; set; } = [];
    }

    public class GenreItem
    {
        public required string Name { get; set; }
        public required int SongCount { get; set; }
        public required int AlbumCount { get; set; }
    }
}
