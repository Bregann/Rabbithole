using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Requests.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Requests;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Lidarr;
using Rabbithole.Domain.Interfaces.Helpers.Requests;

namespace Rabbithole.Domain.Services.Requests
{
    public class RequestListService(
        AppDbContext context,
        ILidarrClient lidarrClient,
        IRequestStatusService requestStatusService,
        IRequestQuotaHelper requestQuotaHelper,
        ICurrentUserHelper currentUserHelper) : IRequestListService
    {
        private const int MaxRequests = 100;

        public async Task<GetRequestsDto> GetRequests()
        {
            var userId = currentUserHelper.UserId;
            var allowance = await requestQuotaHelper.GetAllowance(userId);

            if (!lidarrClient.IsConfigured)
            {
                return new GetRequestsDto { Enabled = false, WeeklyLimit = allowance.WeeklyLimit, UsedThisWeek = allowance.UsedThisWeek };
            }

            var requests = await context.MusicRequests
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.RequestedAt)
                .Take(MaxRequests)
                .ToArrayAsync();

            var progress = await requestStatusService.GetProgress(requests);

            return new GetRequestsDto
            {
                Enabled = true,
                WeeklyLimit = allowance.WeeklyLimit,
                UsedThisWeek = allowance.UsedThisWeek,
                NextFreeAt = allowance.NextFreeAt,
                Requests = [.. requests.Select(request =>
                {
                    var status = progress.GetValueOrDefault(request.Id);

                    return new RequestItem
                    {
                        Id = request.Id,
                        Kind = request.Kind,
                        ArtistName = request.ArtistName,
                        AlbumTitle = request.AlbumTitle,
                        CoverUrl = request.CoverUrl,
                        RequestedAt = request.RequestedAt,
                        Status = status?.Status ?? RequestStatus.Requested,
                        Progress = status?.Progress,
                        StatusMessage = status?.Message
                    };
                })]
            };
        }
    }
}
