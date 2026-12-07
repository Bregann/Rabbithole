using Rabbithole.Domain.DTOs.Shared;

namespace Rabbithole.Domain.DTOs.Radio.Responses
{
    public class GetRadioDto
    {
        /// <summary>e.g. "Sea Glass radio", shown as what's playing</summary>
        public required string Name { get; set; }

        /// <summary>The song (or one of the album's or artist's songs) the radio starts from, then the similar songs</summary>
        public SongItem[] Songs { get; set; } = [];
    }
}
