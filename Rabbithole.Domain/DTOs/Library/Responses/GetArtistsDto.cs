using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetArtistsDto
    {
        public ArtistSummaryItem[] Artists { get; set; } = [];
    }
}
