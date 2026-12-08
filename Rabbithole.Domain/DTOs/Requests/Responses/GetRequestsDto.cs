using Rabbithole.Domain.Enums;

namespace Rabbithole.Domain.DTOs.Requests.Responses
{
    public class GetRequestsDto
    {
        /// <summary>False until Lidarr is set up; the app hides requests then</summary>
        public required bool Enabled { get; set; }

        /// <summary>Requests allowed in any seven days; null when there's no limit</summary>
        public int? WeeklyLimit { get; set; }

        public required int UsedThisWeek { get; set; }

        /// <summary>When the next request frees up, once this week's are used</summary>
        public DateTime? NextFreeAt { get; set; }

        /// <summary>The signed-in user's requests, newest first</summary>
        public RequestItem[] Requests { get; set; } = [];
    }

    public class RequestItem
    {
        public required int Id { get; set; }
        public required RequestKind Kind { get; set; }
        public required string ArtistName { get; set; }
        public string? AlbumTitle { get; set; }
        public string? CoverUrl { get; set; }
        public required DateTime RequestedAt { get; set; }
        public required RequestStatus Status { get; set; }

        /// <summary>0 to 1 while downloading, when the download client reports it</summary>
        public double? Progress { get; set; }

        /// <summary>Why it failed, or what it's waiting on, in Lidarr's words</summary>
        public string? StatusMessage { get; set; }
    }
}
