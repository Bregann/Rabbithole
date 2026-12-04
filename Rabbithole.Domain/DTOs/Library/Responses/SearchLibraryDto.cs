using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class SearchLibraryDto
    {
        public ArtistSummaryItem[] Artists { get; set; } = [];
        public AlbumSummaryItem[] Albums { get; set; } = [];
        public SongItem[] Songs { get; set; } = [];
    }
}
