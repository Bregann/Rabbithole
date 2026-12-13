using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Podcasts.Requests
{
    public class SubscribePodcastRequest
    {
        /// <summary>The podcast's RSS feed, from search or pasted in</summary>
        [MaxLength(2048)]
        public required string FeedUrl { get; set; }
    }
}
