using ATL;
using Rabbithole.Domain.DTOs.AudioTags;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Serilog;

namespace Rabbithole.Domain.Helpers.Audiobooks
{
    /// <summary>Reads tags with ATL.NET, which knows MP3, M4B/M4A, FLAC, Ogg/Opus and WAV, chapters included</summary>
    public class AudioTagReader : IAudioTagReader
    {
        public AudioTagReader()
        {
            // A file with no title tag would otherwise get its file name as its title, hiding that the tag is missing
            ATL.Settings.UseFileNameWhenNoTitle = false;
        }

        public AudioFileTags? Read(string path)
        {
            Track track;

            try
            {
                track = new Track(path);
            }
            catch (Exception ex)
            {
                Log.Warning($"[Audiobooks] Couldn't read {path}: {ex.Message}");
                return null;
            }

            if (track.DurationMs <= 0)
            {
                Log.Warning($"[Audiobooks] {path} doesn't look like audio");
                return null;
            }

            var picture = track.EmbeddedPictures.FirstOrDefault(x => x.PicType == PictureInfo.PIC_TYPE.Front)
                ?? track.EmbeddedPictures.FirstOrDefault();

            return new AudioFileTags
            {
                Title = Clean(track.Title),
                Album = Clean(track.Album),
                Artist = Clean(track.Artist),
                AlbumArtist = Clean(track.AlbumArtist),
                Composer = Clean(track.Composer),
                Description = Clean(track.Description) ?? Clean(track.Comment),
                Year = track.Year is > 0 ? track.Year : null,
                DurationSeconds = track.DurationMs / 1000,
                Chapters = track.Chapters
                    .OrderBy(x => x.StartTime)
                    .Select(x => new AudioFileChapter { Title = Clean(x.Title), StartSeconds = x.StartTime / 1000.0 })
                    .ToArray(),
                Picture = picture?.PictureData
            };
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
