using Rabbithole.Domain.DTOs.Radio;

namespace Rabbithole.Domain.Interfaces.Api.Radio
{
    public interface IRadioSongFilterService
    {
        /// <summary>The signed-in user's filter for radio and stations, read once per queue built</summary>
        Task<RadioSongFilter> GetFilter();
    }
}
