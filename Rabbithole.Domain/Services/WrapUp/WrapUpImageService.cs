using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.DTOs.WrapUp;
using Rabbithole.Domain.Helpers.WrapUp;
using Rabbithole.Domain.Interfaces.Api.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Auth;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Interfaces.Helpers.WrapUp;
using Rabbithole.Domain.Results;
using Serilog;

namespace Rabbithole.Domain.Services.WrapUp
{
    public class WrapUpImageService(IWrapUpService wrapUpService, INavidromeClient navidromeClient, ICurrentUserHelper currentUserHelper, IWrapUpImageRenderer imageRenderer) : IWrapUpImageService
    {
        /// <summary>Art is drawn at 72px; Navidrome's 160 size is the smallest that stays sharp</summary>
        private const int CoverSize = 160;

        public async Task<Result<WrapUpImageResult>> GetShareImage(int year, string? timeZone)
        {
            var wrapUp = await wrapUpService.GetWrapUp(year, timeZone);

            // GetWrapUp only fails for a year that can't have one, which is a bad request here too
            if (!wrapUp.Success)
            {
                return Result.Fail<WrapUpImageResult>(wrapUp.Error);
            }

            var data = wrapUp.Value;

            if (data.ListenCount == 0)
            {
                return Result.NotFoundFail<WrapUpImageResult>($"You haven't listened to anything in {year}");
            }

            var credentials = await currentUserHelper.GetCredentials();
            var songs = data.TopSongs.Take(WrapUpImageRenderer.ShownCount).ToArray();
            var artists = data.TopArtists.Take(WrapUpImageRenderer.ShownCount).ToArray();

            var songCovers = await Task.WhenAll(songs.Select(x => GetCover(credentials, x.Song?.CoverArtId)));
            var artistPictures = await Task.WhenAll(artists.Select(x => GetCover(credentials, x.Artist?.CoverArtId)));

            var image = imageRenderer.Render(new WrapUpImageContent
            {
                Year = data.Year,
                IsFinished = data.IsFinished,
                Minutes = data.Minutes,
                ListenCount = data.ListenCount,
                TopSongs = [.. songs.Select((x, i) => new WrapUpImageEntry { Title = x.Title, Subtitle = x.ArtistName, Image = songCovers[i] })],
                TopArtists = [.. artists.Select((x, i) => new WrapUpImageEntry { Title = x.Name, Image = artistPictures[i] })]
            });

            Log.Information($"[WrapUp] Drew the {year} share image for {credentials.Username}");
            return Result.Ok(new WrapUpImageResult { Content = image, ContentType = "image/png", FileName = $"rabbithole-wrap-up-{year}.png" });
        }

        /// <summary>The artwork's bytes, or null when there's no cover id or Navidrome has no cover for it</summary>
        private async Task<byte[]?> GetCover(NavidromeCredentials credentials, string? coverArtId)
        {
            if (coverArtId == null)
            {
                return null;
            }

            var cover = await navidromeClient.GetCoverArt(credentials, coverArtId, CoverSize);

            if (cover == null)
            {
                return null;
            }

            await using var content = cover.Content;
            using var memory = new MemoryStream();
            await content.CopyToAsync(memory);
            return memory.ToArray();
        }
    }
}
