using Rabbithole.Domain.DTOs.Audiobooks;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using System.Text.RegularExpressions;

namespace Rabbithole.Domain.Helpers.Audiobooks
{
    /// <summary>
    /// Walks the audiobooks folder. Each folder with audio files in it is one book (Author/Title/*.mp3), with "CD 1",
    /// "Disc 2" and "Part 3" folders joined into the book above them. The exception is a folder of .m4b files with
    /// different names (Author/Dune.m4b, Author/Dune Messiah.m4b): an .m4b is usually a whole book, so each is one
    /// </summary>
    public partial class AudiobookFolderScanner : IAudiobookFolderScanner
    {
        [GeneratedRegex(@"^(cd|disc|disk|part)\s*\d+$", RegexOptions.IgnoreCase)]
        private static partial Regex DiscFolder();

        [GeneratedRegex(@"[\d\s\p{P}]+")]
        private static partial Regex DigitsAndPunctuation();

        public AudiobookFolder[] FindBooks(string rootPath)
        {
            var books = new List<AudiobookFolder>();
            Visit(rootPath, new DirectoryInfo(rootPath), books);
            return books.OrderByNatural(x => x.RelativePath).ToArray();
        }

        private void Visit(string rootPath, DirectoryInfo directory, List<AudiobookFolder> books)
        {
            var subdirectories = SafeDirectories(directory);
            var discs = subdirectories.Where(x => DiscFolder().IsMatch(x.Name)).OrderByNatural(x => x.Name).ToArray();
            var files = AudioFiles(directory).Concat(discs.SelectMany(AudioFiles)).ToArray();

            if (IsSeparateBooks(files))
            {
                books.AddRange(files.Select(x => ToBook(rootPath, x.FullName, [x], null)));
            }
            else if (files.Length > 0)
            {
                books.Add(ToBook(rootPath, directory.FullName, files, FindCover(directory)));
            }

            foreach (var subdirectory in subdirectories.Except(files.Length > 0 ? discs : []))
            {
                Visit(rootPath, subdirectory, books);
            }
        }

        /// <summary>Several .m4b files whose names differ by more than a number: separate books rather than parts of one</summary>
        private static bool IsSeparateBooks(FileInfo[] files) =>
            files.Length > 1
            && files.All(x => x.Extension.Equals(".m4b", StringComparison.OrdinalIgnoreCase))
            && files.Select(x => DigitsAndPunctuation().Replace(Path.GetFileNameWithoutExtension(x.Name), "").ToLowerInvariant()).Distinct().Count() > 1;

        /// <summary>A book is known by its folder, or by its file when it's one of several .m4b books in a folder</summary>
        private static AudiobookFolder ToBook(string rootPath, string bookPath, FileInfo[] files, string? coverImagePath) => new()
        {
            RelativePath = RelativePath(rootPath, bookPath),
            Files = files.Select(x => new AudiobookFolderFile
            {
                RelativePath = RelativePath(rootPath, x.FullName),
                FullPath = x.FullName,
                SizeBytes = x.Length,
                ModifiedAt = x.LastWriteTimeUtc
            }).ToArray(),
            CoverImagePath = coverImagePath
        };

        private static FileInfo[] AudioFiles(DirectoryInfo directory) =>
            SafeFiles(directory).Where(x => x.Name.IsAudioFile()).OrderByNatural(x => x.Name).ToArray();

        /// <summary>cover.jpg and the like first, then any image in the folder</summary>
        private static string? FindCover(DirectoryInfo directory)
        {
            var images = SafeFiles(directory).Where(x => x.Name.IsImageFile()).OrderByNatural(x => x.Name).ToArray();
            return (images.FirstOrDefault(x => x.Name.IsCoverImageName()) ?? images.FirstOrDefault())?.FullName;
        }

        // Hidden folders (.stfolder, @eaDir from a NAS) and unreadable ones are skipped rather than stopping the scan
        private static DirectoryInfo[] SafeDirectories(DirectoryInfo directory)
        {
            try
            {
                return directory.GetDirectories().Where(x => !x.Name.StartsWith('.') && !x.Name.StartsWith('@')).OrderByNatural(x => x.Name).ToArray();
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                return [];
            }
        }

        private static FileInfo[] SafeFiles(DirectoryInfo directory)
        {
            try
            {
                return directory.GetFiles().Where(x => !x.Name.StartsWith('.')).ToArray();
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                return [];
            }
        }

        private static string RelativePath(string rootPath, string fullPath) => Path.GetRelativePath(rootPath, fullPath).Replace('\\', '/');
    }
}
