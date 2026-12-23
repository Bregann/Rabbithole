using ATL;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.MockNavidrome;

namespace Rabbithole.Tests.Infrastructure
{
    /// <summary>A throwaway folder of real (tiny, generated) audio files for the scanner, tag reader and streamer tests</summary>
    public sealed class TestAudioFolder : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"rabbithole-tests-{Guid.NewGuid():N}");

        public TestAudioFolder()
        {
            Directory.CreateDirectory(Root);
        }

        /// <summary>Writes a WAV of the given length, tagged by the callback if there is one. Returns its full path</summary>
        public string WriteAudio(string relativePath, int seconds = 2, Action<Track>? tag = null)
        {
            var path = WriteFile(relativePath, MockMedia.SongWav(relativePath, seconds));

            if (tag != null)
            {
                var track = new Track(path, AudioTagReader.ReadOptions);
                tag(track);
                track.Save();
            }

            return path;
        }

        public string WriteFile(string relativePath, byte[] content)
        {
            var path = FullPath(relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, content);
            return path;
        }

        public string FullPath(string relativePath) => Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));

        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }
    }
}
