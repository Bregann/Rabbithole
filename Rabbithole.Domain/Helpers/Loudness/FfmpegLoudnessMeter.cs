using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Loudness;
using Rabbithole.Domain.Interfaces.Helpers.Processes;

namespace Rabbithole.Domain.Helpers.Loudness
{
    /// <summary>
    /// Measures with ffmpeg's ebur128 filter (in the API image for YouTube downloads already). The audio goes to a temporary
    /// file first, as ffmpeg can't read some .m4a files from a pipe
    /// </summary>
    public class FfmpegLoudnessMeter(IProcessRunner processRunner) : ILoudnessMeter
    {
        public const string ExecutableName = "ffmpeg";

        private static readonly TimeSpan _timeout = TimeSpan.FromMinutes(5);

        public async Task<double?> Measure(Stream audio)
        {
            var path = Path.Combine(Path.GetTempPath(), $"rabbithole-loudness-{Guid.NewGuid():N}");

            try
            {
                await using (var file = File.Create(path))
                {
                    await audio.CopyToAsync(file);
                }

                // One thread, so it stays out of the way of the music. The first audio stream only: covers are video streams
                var result = await processRunner.Run(ExecutableName,
                    ["-nostdin", "-hide_banner", "-nostats", "-threads", "1", "-i", path, "-map", "0:a:0", "-af", "ebur128=framelog=quiet", "-f", "null", "-"], _timeout);

                return result.ExitCode == 0 ? result.Error.ParseIntegratedLoudness() : null;
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
