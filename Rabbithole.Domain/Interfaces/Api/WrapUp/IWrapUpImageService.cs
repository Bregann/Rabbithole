using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.WrapUp
{
    public interface IWrapUpImageService
    {
        /// <summary>
        /// The year's share image: the top five songs and artists, the minutes listened and the songs played, with the
        /// library's artwork where it has it
        /// </summary>
        Task<Result<WrapUpImageResult>> GetShareImage(int year, string? timeZone);
    }
}
