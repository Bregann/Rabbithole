using System.Buffers.Binary;
using System.Text;

namespace Rabbithole.Domain.Helpers.FakeNavidrome
{
    /// <summary>Generated cover art and audio for the DEBUG fake Navidrome</summary>
    public static class FakeMedia
    {
        private const int SampleRate = 11025;

        /// <summary>A flat colour with a soft glowing disc, like the covers on the design canvas</summary>
        public static byte[] CoverArtSvg(string background, string glow, string seed)
        {
            var hash = StableHash.Of(seed);
            var x = 20 + (hash % 60);
            var y = 20 + (hash / 7 % 60);
            var radius = 18 + (hash / 13 % 18);

            var svg = $"""
                <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100" width="600" height="600">
                <rect width="100" height="100" fill="{background}"/>
                <circle cx="{x}" cy="{y}" r="{radius + 14}" fill="{glow}" opacity="0.12"/>
                <circle cx="{x}" cy="{y}" r="{radius}" fill="{glow}"/>
                </svg>
                """;

            return Encoding.UTF8.GetBytes(svg);
        }

        /// <summary>
        /// A gentle arpeggio as a 16-bit mono WAV of the given length, so streaming, seeking and the
        /// progress bar all behave like a real song. The chord is picked from the song id.
        /// </summary>
        public static byte[] SongWav(string songId, int durationSeconds)
        {
            double[][] chords =
            [
                [261.63, 329.63, 392.00, 493.88],
                [220.00, 261.63, 329.63, 392.00],
                [196.00, 246.94, 293.66, 369.99],
                [174.61, 220.00, 261.63, 329.63]
            ];

            var chord = chords[StableHash.Of(songId) % chords.Length];
            var sampleCount = durationSeconds * SampleRate;
            var data = new byte[44 + (sampleCount * 2)];

            WriteHeader(data, sampleCount);

            var noteLength = SampleRate / 4;
            for (var i = 0; i < sampleCount; i++)
            {
                var note = chord[i / noteLength % chord.Length];
                var t = (double)i / SampleRate;
                var envelope = Math.Exp(-3.0 * (i % noteLength) / noteLength);
                var sample = envelope * (0.55 * Math.Sin(2 * Math.PI * note * t) + 0.2 * Math.Sin(2 * Math.PI * note * 2 * t));
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(44 + (i * 2)), (short)(sample * 9000));
            }

            return data;
        }

        private static void WriteHeader(byte[] data, int sampleCount)
        {
            var span = data.AsSpan();
            Encoding.ASCII.GetBytes("RIFF").CopyTo(span);
            BinaryPrimitives.WriteInt32LittleEndian(span[4..], 36 + (sampleCount * 2));
            Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(span[8..]);
            BinaryPrimitives.WriteInt32LittleEndian(span[16..], 16);
            BinaryPrimitives.WriteInt16LittleEndian(span[20..], 1);
            BinaryPrimitives.WriteInt16LittleEndian(span[22..], 1);
            BinaryPrimitives.WriteInt32LittleEndian(span[24..], SampleRate);
            BinaryPrimitives.WriteInt32LittleEndian(span[28..], SampleRate * 2);
            BinaryPrimitives.WriteInt16LittleEndian(span[32..], 2);
            BinaryPrimitives.WriteInt16LittleEndian(span[34..], 16);
            Encoding.ASCII.GetBytes("data").CopyTo(span[36..]);
            BinaryPrimitives.WriteInt32LittleEndian(span[40..], sampleCount * 2);
        }
    }
}
