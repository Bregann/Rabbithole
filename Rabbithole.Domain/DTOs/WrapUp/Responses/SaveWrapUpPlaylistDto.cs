namespace Rabbithole.Domain.DTOs.WrapUp.Responses
{
    public class SaveWrapUpPlaylistDto
    {
        public required string PlaylistId { get; set; }
        public required string Name { get; set; }
        public required int SongCount { get; set; }
    }
}
