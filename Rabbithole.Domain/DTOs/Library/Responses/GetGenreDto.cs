namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetGenreDto
    {
        /// <summary>As Navidrome spells it, which may differ in case from what was asked for</summary>
        public required string Name { get; set; }

        public required int SongCount { get; set; }
        public required int AlbumCount { get; set; }
    }
}
