using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Player;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Player
{
    /// <summary>
    /// Proxies Navidrome's stream so the clients never talk to Navidrome directly. The Range header is passed
    /// through so seeking works, and the URL is stable per song and quality so cached copies are recognised.
    /// </summary>
    public class PlayerStreamService(INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper) : IPlayerStreamService
    {
        public async Task<Result<StreamResult>> Stream(string songId, StreamQuality quality, string? range)
        {
            // For Original, a max bit rate of 0 means "no limit" and no format means "don't transcode",
            // so Navidrome sends the file as it is
            var maxBitRate = quality switch
            {
                StreamQuality.High => 320,
                StreamQuality.Medium => 192,
                StreamQuality.Low => 128,
                _ => 0
            };

            var format = quality == StreamQuality.Original ? null : "mp3";

            var credentials = await currentUserHelper.GetCredentials();
            var stream = await navidromeClient.Stream(credentials, songId, maxBitRate, format, range);

            if (stream == null)
            {
                return Result.NotFoundFail<StreamResult>("Song not found");
            }

            return Result.Ok(new StreamResult
            {
                Content = stream.Content,
                ContentType = stream.ContentType,
                ContentLength = stream.ContentLength,
                ContentRange = stream.ContentRange,
                IsPartial = stream.IsPartial,
                AcceptsRanges = stream.AcceptsRanges
            });
        }
    }
}
