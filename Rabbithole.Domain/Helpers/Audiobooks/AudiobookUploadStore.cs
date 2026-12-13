using Rabbithole.Domain.DTOs.Audiobooks;
using Rabbithole.Domain.Extensions;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;

namespace Rabbithole.Domain.Helpers.Audiobooks
{
    /// <summary>
    /// Stages uploads in .uploads inside the audiobooks folder: the scan skips hidden folders, and being on the same disk
    /// makes finishing an upload a move rather than a copy of a gigabyte or two
    /// </summary>
    public class AudiobookUploadStore(IAudiobookPathHelper audiobookPathHelper) : IAudiobookUploadStore
    {
        public const string StagingFolderName = ".uploads";

        public bool IsAvailable => audiobookPathHelper.GetRootPath() != null;

        public bool BookFolderExists(string author, string title) => Directory.Exists(BookFolder(author, title));

        public long FreeSpaceBytes() => new DriveInfo(Root()).AvailableFreeSpace;

        public void CreateStaging(Guid uploadId) => Directory.CreateDirectory(StagingFolder(uploadId));

        public async Task<long> WriteChunk(Guid uploadId, StagedUploadFile file, long offset, Stream chunk, long maxBytes)
        {
            await using var stream = new FileStream(StagedFilePath(uploadId, file), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            stream.SetLength(offset);
            stream.Seek(offset, SeekOrigin.Begin);

            var buffer = new byte[81920];
            long written = 0;
            int read;

            while ((read = await chunk.ReadAsync(buffer)) > 0)
            {
                written += read;

                if (written > maxBytes)
                {
                    stream.SetLength(offset);
                    return written;
                }

                await stream.WriteAsync(buffer.AsMemory(0, read));
            }

            return written;
        }

        /// <summary>Staged under its index and extension, so the name it came with never touches the disk until it's checked</summary>
        public string StagedFilePath(Guid uploadId, StagedUploadFile file) =>
            Path.Combine(StagingFolder(uploadId), $"{file.Index}{Path.GetExtension(file.FileName).ToLowerInvariant()}");

        public string MoveIntoLibrary(Guid uploadId, string author, string title, StagedUploadFile[] files)
        {
            var bookFolder = BookFolder(author, title);
            // Named in a folder of their own, so a file called "1.mp3" can't land on the staged file for index 1
            var named = Path.Combine(StagingFolder(uploadId), "book");
            Directory.CreateDirectory(named);

            foreach (var file in files)
            {
                File.Move(StagedFilePath(uploadId, file), Path.Combine(named, file.FileName));
            }

            Directory.CreateDirectory(Path.GetDirectoryName(bookFolder)!);
            Directory.Move(named, bookFolder);
            DeleteStaging(uploadId);
            return bookFolder.ToRelativePath(Root());
        }

        public void DeleteStaging(Guid uploadId)
        {
            var staging = StagingFolder(uploadId);

            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, true);
            }
        }

        private string Root() => audiobookPathHelper.GetRootPath() ?? throw new InvalidOperationException("The audiobooks folder isn't set up");

        private string StagingFolder(Guid uploadId) => Path.Combine(Root(), StagingFolderName, uploadId.ToString("N"));

        /// <summary>Author and title come already made safe as single folder names, so this can't leave the audiobooks folder</summary>
        private string BookFolder(string author, string title) => Path.Combine(Root(), author, title);
    }
}
