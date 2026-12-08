using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.DTOs.WrapUp.Responses;

namespace Rabbithole.Domain.Interfaces.Api.WrapUp
{
    /// <summary>Reads the signed-in user's listen history</summary>
    public interface IListenHistoryService
    {
        /// <summary>The years with listens in the time zone, newest first</summary>
        Task<WrapUpYearItem[]> GetYears(TimeZoneInfo zone);

        /// <summary>The year's listens, from midnight on 1 January in the time zone</summary>
        Task<ListenRecord[]> GetListens(int year, TimeZoneInfo zone);

        /// <summary>True when ListenBrainz is linked and its listens haven't been copied in yet</summary>
        Task<bool> IsImportingListenBrainz();
    }
}
