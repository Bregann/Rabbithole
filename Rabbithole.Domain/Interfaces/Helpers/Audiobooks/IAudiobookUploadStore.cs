using Rabbithole.Domain.DTOs.Audiobooks;

namespace Rabbithole.Domain.Interfaces.Helpers.Audiobooks
{
    /// <summary>The files of uploads in progress, staged in a hidden folder inside the audiobooks folder</summary>
    public interface IAudiobookUploadStore
    {
        /// <summary>False when the audiobooks folder isn't set up</summary>
        bool IsAvailable { get; }

        /// <summary>Whether Author/Title is already in the library</summary>
        bool BookFolderExists(string author, string title);

        /// <summary>Free space on the disk holding the audiobooks folder</summary>
        long FreeSpaceBytes();

        void CreateStaging(Guid uploadId);

        /// <summary>
        /// Writes the chunk at offset and returns how many bytes it held. Reads at most maxBytes + 1, so a chunk running past
        /// the end of the file is caught without reading it all; that much is never kept
        /// </summary>
        Task<long> WriteChunk(Guid uploadId, StagedUploadFile file, long offset, Stream chunk, long maxBytes);

        string StagedFilePath(Guid uploadId, StagedUploadFile file);

        /// <summary>Moves the staged files into Author/Title under their names; returns that folder relative to the audiobooks folder</summary>
        string MoveIntoLibrary(Guid uploadId, string author, string title, StagedUploadFile[] files);

        void DeleteStaging(Guid uploadId);
    }
}
