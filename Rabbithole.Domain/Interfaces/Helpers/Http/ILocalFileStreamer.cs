using Rabbithole.Domain.DTOs.Player;

namespace Rabbithole.Domain.Interfaces.Helpers.Http
{
    public interface ILocalFileStreamer
    {
        /// <summary>The file, or the part a Range header asks for, ready to pass on as a stream response. Null when the file is gone</summary>
        StreamResult? Open(string fullPath, string contentType, string? range);
    }
}
