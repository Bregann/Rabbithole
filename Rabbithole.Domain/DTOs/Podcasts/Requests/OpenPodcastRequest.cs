using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Podcasts.Requests
{
    public class OpenPodcastRequest
    {
        /// <summary>The podcast's RSS feed, from search</summary>
        [MaxLength(2048)]
        public required string FeedUrl { get; set; }
    }
}
