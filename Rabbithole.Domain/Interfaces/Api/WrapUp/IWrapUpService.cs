using Rabbithole.Domain.DTOs.WrapUp.Responses;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Interfaces.Api.WrapUp
{
    /// <summary>The signed-in user's year in listening. The time zone is an IANA id ("Europe/London"); UTC when missing or unknown</summary>
    public interface IWrapUpService
    {
        Task<GetWrapUpYearsDto> GetWrapUpYears(string? timeZone);
        Task<Result<GetWrapUpDto>> GetWrapUp(int year, string? timeZone);
    }
}
