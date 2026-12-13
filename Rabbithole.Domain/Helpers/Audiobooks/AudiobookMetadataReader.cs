using Rabbithole.Domain.DTOs.Audiobooks;
using Rabbithole.Domain.DTOs.AudioTags;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Serilog;

namespace Rabbithole.Domain.Helpers.Audiobooks
{
    /// <summary>
    /// Works out a book from its files' tags, falling back to the folders (Author/Title) where tags are missing. Chapters
    /// come from the files' chapter marks; a file without any is one chapter
    /// </summary>
    public class AudiobookMetadataReader(IAudioTagReader audioTagReader) : IAudiobookMetadataReader
    {
        public AudiobookMetadata? Read(AudiobookFolder folder)
        {
            var files = folder.Files
                .Select(file => (File: file, Tags: audioTagReader.Read(file.FullPath)))
                .Where(x => x.Tags != null)
                .Select(x => (x.File, Tags: x.Tags!))
                .ToArray();

            if (files.Length == 0)
            {
                Log.Warning($"[Audiobooks] Nothing playable in {folder.RelativePath}");
                return null;
            }

            var first = files[0].Tags;
            var segments = folder.RelativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var folderName = Path.GetFileNameWithoutExtension(segments.LastOrDefault() ?? folder.RelativePath);
            var singleFile = files.Length == 1;

            var title = first.Album ?? (singleFile ? first.Title : null) ?? folderName;
            var author = first.AlbumArtist ?? first.Artist ?? (segments.Length > 1 ? segments[^2] : null);
            var narrator = first.Composer != null && !first.Composer.Equals(author, StringComparison.OrdinalIgnoreCase) ? first.Composer : null;

            var storedFiles = files.Select(x => new AudiobookMetadataFile
            {
                RelativePath = x.File.RelativePath,
                Title = singleFile ? title : x.Tags.Title ?? UntaggedTitle(folder.RelativePath, x.File.RelativePath),
                DurationSeconds = (int)Math.Round(x.Tags.DurationSeconds),
                ContentType = x.File.RelativePath.ToAudioContentType(),
                SizeBytes = x.File.SizeBytes
            }).ToArray();

            return new AudiobookMetadata
            {
                Title = title,
                Author = author,
                Narrator = narrator,
                Description = files.Select(x => x.Tags.Description).FirstOrDefault(x => x != null),
                Year = first.Year,
                Files = storedFiles,
                Chapters = files.SelectMany((x, i) => ChaptersOf(x.Tags, i, storedFiles[i].Title)).ToArray(),
                Cover = files.Select(x => x.Tags.Picture).FirstOrDefault(x => x != null) ?? ReadCoverImage(folder.CoverImagePath)
            };
        }

        /// <summary>The file's chapter marks (untitled ones numbered); or the whole file as one chapter</summary>
        private static IEnumerable<AudiobookMetadataChapter> ChaptersOf(AudioFileTags tags, int fileIndex, string fileTitle)
        {
            var marks = tags.Chapters.Where(x => x.StartSeconds < tags.DurationSeconds).ToArray();

            if (marks.Length == 0)
            {
                yield return new AudiobookMetadataChapter { Title = fileTitle, FileIndex = fileIndex, StartSeconds = 0, DurationSeconds = tags.DurationSeconds };
                yield break;
            }

            for (var i = 0; i < marks.Length; i++)
            {
                var end = i + 1 < marks.Length ? marks[i + 1].StartSeconds : tags.DurationSeconds;

                yield return new AudiobookMetadataChapter
                {
                    Title = marks[i].Title ?? $"Chapter {i + 1}",
                    FileIndex = fileIndex,
                    StartSeconds = marks[i].StartSeconds,
                    DurationSeconds = Math.Max(0, end - marks[i].StartSeconds)
                };
            }
        }

        /// <summary>The file's name, after its disc folder if it's in one: each CD usually starts again at Track 1</summary>
        private static string UntaggedTitle(string bookPath, string filePath)
        {
            var name = Path.GetFileNameWithoutExtension(filePath);
            var relative = filePath.ToRelativePath(bookPath);
            var lastSlash = relative.LastIndexOf('/');

            return lastSlash < 0 ? name : $"{relative[..lastSlash].Replace("/", " · ")} · {name}";
        }

        private static byte[]? ReadCoverImage(string? path)
        {
            if (path == null)
            {
                return null;
            }

            try
            {
                return File.ReadAllBytes(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warning($"[Audiobooks] Couldn't read the cover {path}: {ex.Message}");
                return null;
            }
        }
    }
}
