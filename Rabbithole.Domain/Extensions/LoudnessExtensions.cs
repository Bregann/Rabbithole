using Rabbithole.Domain.DTOs.Navidrome;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Extensions
{
    public static partial class LoudnessExtensions
    {
        /// <summary>The loudness ReplayGain's track gain brings every song to</summary>
        private const double ReplayGainReferenceLufs = -18;

        /// <summary>Anything quieter is silence: ffmpeg reports -70 when there's nothing to measure</summary>
        private const double SilenceLufs = -60;

        /// <summary>
        /// The loudness the file's ReplayGain tag stands for. Null without a tag: older Navidromes send a gain of 0 and a peak
        /// of 0 or 1 for a file that has none
        /// </summary>
        public static double? TaggedLoudness(this NavidromeSong song)
        {
            if (song.ReplayGain?.TrackGain is not { } gain || (gain == 0 && song.ReplayGain.TrackPeak is null or 0 or 1))
            {
                return null;
            }

            return ReplayGainReferenceLufs - gain;
        }

        /// <summary>The integrated loudness from the summary ffmpeg's ebur128 filter ends with ("I: -9.3 LUFS"). Null for silence</summary>
        public static double? ParseIntegratedLoudness(this string ffmpegOutput)
        {
            var match = IntegratedLoudness().Matches(ffmpegOutput).LastOrDefault();

            if (match == null || !double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var loudness))
            {
                return null;
            }

            return loudness > SilenceLufs ? loudness : null;
        }

        [GeneratedRegex(@"\bI:\s+(-?[\d.]+) LUFS")]
        private static partial Regex IntegratedLoudness();
    }
}
