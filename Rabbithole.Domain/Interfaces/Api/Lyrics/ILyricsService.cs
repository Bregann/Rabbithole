using Rabbithole.Domain.DTOs.Lyrics.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.Lyrics
{
    public interface ILyricsService
    {
        /// <summary>Navidrome's lyrics for the song, else LRCLIB's. A song with none is a success with no lines</summary>
        Task<Result<GetLyricsDto>> GetLyrics(string songId);
    }
}
