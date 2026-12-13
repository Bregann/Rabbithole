using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Library;
using Rabbithole.Domain.DTOs.Player;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Http;
using Rabbithole.Domain.Results;

namespace Rabbithole.Domain.Services.Audiobooks
{
    /// <summary>Audiobooks play straight from the folder, untranscoded: the quality setting doesn't apply</summary>
    public class AudiobookMediaService(AppDbContext context, IAudiobookPathHelper audiobookPathHelper, ILocalFileStreamer localFileStreamer) : IAudiobookMediaService
    {
        public async Task<Result<StreamResult>> StreamPart(int audiobookFileId, string? range)
        {
            var file = await context.AudiobookFiles
                .Where(x => x.Id == audiobookFileId)
                .Select(x => new { x.RelativePath, x.ContentType })
                .FirstOrDefaultAsync();

            if (file == null)
            {
                return Result.NotFoundFail<StreamResult>("Audiobook not found");
            }

            var fullPath = audiobookPathHelper.ResolvePath(file.RelativePath);
            var stream = fullPath == null ? null : localFileStreamer.Open(fullPath, file.ContentType, range);

            if (stream == null)
            {
                return Result.NotFoundFail<StreamResult>("This audiobook's file has gone. Scan the audiobooks folder again");
            }

            return Result.Ok(stream);
        }

        /// <summary>The smallest stored size that's big enough, or the biggest there is</summary>
        public async Task<Result<CoverArtResult>> GetCover(int audiobookId, int size)
        {
            var covers = await context.AudiobookCovers
                .Where(x => x.AudiobookId == audiobookId)
                .OrderBy(x => x.Size)
                .Select(x => new { x.Size, x.Data, x.ContentType })
                .ToArrayAsync();

            var cover = covers.FirstOrDefault(x => x.Size >= size) ?? covers.LastOrDefault();

            if (cover == null)
            {
                return Result.NotFoundFail<CoverArtResult>("Cover art not found");
            }

            return Result.Ok(new CoverArtResult { Content = new MemoryStream(cover.Data, false), ContentType = cover.ContentType });
        }
    }
}
