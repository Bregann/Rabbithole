using ATL;
using Rabbithole.Domain.DTOs.AudioTags;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Serilog;

namespace Rabbithole.Domain.Helpers.Audiobooks
{
    /// <summary>Reads tags with ATL.NET, which knows MP3, M4B/M4A, FLAC, Ogg/Opus and WAV, chapters included</summary>
    public class AudioTagReader : IAudioTagReader
    {
        /// <summary>
        /// Options for every ATL read. A file with no title tag would otherwise get its file name as its title,
        /// hiding that the tag is missing (and writing the file name back as the title if the track is saved)
        /// </summary>
        public static readonly ReadWriteOptions ReadOptions = new() { UseFileNameWhenNoTitle = false };

        public AudioFileTags? Read(string path)
        {
            Track track;

            try
            {
                track = new Track(path, ReadOptions);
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
                Title = track.Title.TrimToNull(),
                Album = track.Album.TrimToNull(),
                Artist = track.Artist.TrimToNull(),
                AlbumArtist = track.AlbumArtist.TrimToNull(),
                Composer = track.Composer.TrimToNull(),
                Description = track.Description.TrimToNull() ?? track.Comment.TrimToNull(),
                Year = track.Year is > 0 ? track.Year : null,
                DurationSeconds = track.DurationMs / 1000,
                Chapters = track.Chapters
                    .OrderBy(x => x.StartTime)
                    .Select(x => new AudioFileChapter { Title = x.Title.TrimToNull(), StartSeconds = x.StartTime / 1000.0 })
                    .ToArray(),
                Picture = picture?.PictureData
            };
        }
    }
}
