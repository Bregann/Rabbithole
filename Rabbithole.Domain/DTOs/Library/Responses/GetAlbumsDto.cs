using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Library.Responses
{
    public class GetAlbumsDto
    {
        public AlbumSummaryItem[] Albums { get; set; } = [];

        /// <summary>False once the last page has been returned</summary>
        public required bool HasMore { get; set; }
    }
}
