using Rabbithole.Domain.DTOs.Podcasts;
using Rabbithole.Domain.Interfaces.Helpers.Podcasts;
using Rabbithole.Domain.MockNavidrome;
using SkiaSharp;

namespace Rabbithole.Domain.MockPodcasts
{
    /// <summary>DEBUG-only podcast host: generated audio for each episode and generated artwork for each podcast</summary>
    public class MockPodcastMediaClient : IPodcastMediaClient
    {
        private readonly Lock _lock = new();
        private readonly Dictionary<string, byte[]> _audioCache = [];

        public Task<RemoteFile?> GetAudio(string url, string? range)
        {
            var parts = url.Replace($"{MockPodcastData.MediaHost}/", "", StringComparison.Ordinal).Split('/');

            if (parts.Length != 2 || !int.TryParse(parts[1].Replace(".wav", "", StringComparison.Ordinal), out var number)
                || MockPodcastData.Podcasts.All(x => x.Slug != parts[0]))
            {
                return Task.FromResult<RemoteFile?>(null);
            }

            var audio = GetWav(url, MockPodcastData.EpisodeSeconds(parts[0], number));
            var (start, end) = ParseRange(range, audio.Length);
            var length = end - start + 1;

            return Task.FromResult<RemoteFile?>(new RemoteFile
            {
                Content = new MemoryStream(audio, (int)start, (int)length, false),
                ContentType = "audio/wav",
                ContentLength = length,
                ContentRange = range == null ? null : $"bytes {start}-{end}/{audio.Length}",
                IsPartial = range != null,
                AcceptsRanges = true
            });
        }

        public Task<RemoteImage?> GetImage(string url)
        {
            var podcast = MockPodcastData.Podcasts.FirstOrDefault(x => x.ImageUrl == url);

            if (podcast == null)
            {
                return Task.FromResult<RemoteImage?>(null);
            }

            return Task.FromResult<RemoteImage?>(new RemoteImage { Data = Artwork(podcast), ContentType = "image/png" });
        }

        /// <summary>A flat colour with a big soft disc and the podcast's initials, like the mock library's covers</summary>
        private static byte[] Artwork(MockPodcast podcast)
        {
            const int Size = 1200;
            using var surface = SKSurface.Create(new SKImageInfo(Size, Size));
            var canvas = surface.Canvas;
            canvas.Clear(SKColor.Parse(podcast.Background));

            using var glow = new SKPaint { Color = SKColor.Parse(podcast.Glow), IsAntialias = true };
            canvas.DrawCircle(Size * 0.68f, Size * 0.36f, Size * 0.24f, glow);

            using var font = new SKFont(SKTypeface.Default, Size * 0.2f);
            using var ink = new SKPaint { Color = SKColors.White.WithAlpha(230), IsAntialias = true };
            var initials = string.Concat(podcast.Title.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(x => char.IsLetter(x[0])).Take(2).Select(x => x[0]));
            canvas.DrawText(initials, Size * 0.08f, Size * 0.9f, SKTextAlign.Left, font, ink);

            using var image = surface.Snapshot();
            using var png = image.Encode(SKEncodedImageFormat.Png, 100);
            return png.ToArray();
        }

        private byte[] GetWav(string url, int seconds)
        {
            lock (_lock)
            {
                if (_audioCache.TryGetValue(url, out var cached))
                {
                    return cached;
                }

                if (_audioCache.Count >= 4)
                {
                    _audioCache.Remove(_audioCache.Keys.First());
                }

                var audio = MockMedia.SongWav(url, seconds);
                _audioCache[url] = audio;
                return audio;
            }
        }

        private static (long Start, long End) ParseRange(string? range, long length)
        {
            if (range == null || !range.StartsWith("bytes=", StringComparison.Ordinal))
            {
                return (0, length - 1);
            }

            var parts = range["bytes=".Length..].Split('-');
            var start = long.TryParse(parts[0], out var s) ? s : 0;
            var end = parts.Length > 1 && long.TryParse(parts[1], out var e) ? Math.Min(e, length - 1) : length - 1;
            return (Math.Min(start, length - 1), end);
        }
    }
}
