using Microsoft.AspNetCore.Mvc;

namespace Rabbithole.Core.ActionResults
{
    /// <summary>
    /// Copies a proxied upstream body (a Navidrome stream or cover) to the response, keeping its status, length and
    /// Content-Range. FileStreamResult can't do this: it only does its own range processing on seekable streams.
    /// </summary>
    public class ProxiedStreamResult(Stream content, string contentType) : IActionResult
    {
        public long? ContentLength { get; init; }
        public string? ContentRange { get; init; }
        public bool IsPartial { get; init; }
        public bool AcceptsRanges { get; init; }
        public string? CacheControl { get; init; }

        public async Task ExecuteResultAsync(ActionContext context)
        {
            var response = context.HttpContext.Response;

            await using (content)
            {
                response.StatusCode = IsPartial ? StatusCodes.Status206PartialContent : StatusCodes.Status200OK;
                response.ContentType = contentType;
                response.ContentLength = ContentLength;

                if (ContentRange != null)
                {
                    response.Headers.ContentRange = ContentRange;
                }

                if (AcceptsRanges)
                {
                    response.Headers.AcceptRanges = "bytes";
                }

                if (CacheControl != null)
                {
                    response.Headers.CacheControl = CacheControl;
                }

                try
                {
                    await content.CopyToAsync(response.Body, context.HttpContext.RequestAborted);
                }
                catch (OperationCanceledException)
                {
                    // The player skipped or seeked and dropped the connection; nothing to report
                }
            }
        }
    }
}
