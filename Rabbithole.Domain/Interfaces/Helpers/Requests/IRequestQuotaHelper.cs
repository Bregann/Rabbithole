using Rabbithole.Domain.DTOs.Requests;

namespace Rabbithole.Domain.Interfaces.Helpers.Requests
{
    /// <summary>The weekly request limit (the LidarrWeeklyRequestLimit setting), counted over the last seven days</summary>
    public interface IRequestQuotaHelper
    {
        Task<RequestAllowance> GetAllowance(int userId);
    }
}
