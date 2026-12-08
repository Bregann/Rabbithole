using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.Database.Models;
using Rabbithole.Domain.DTOs.Audiobooks;
using Rabbithole.Domain.Interfaces.Api.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Images;
using Serilog;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Rabbithole.Domain.Services.Audiobooks
{
    /// <summary>
    /// Keeps the books in step with the audiobooks folder: new folders are added, changed ones reread, missing ones removed.
    /// A book whose files haven't changed isn't reread, so a scan of an unchanged library only lists the folder
    /// </summary>
    public class AudiobookScanService(AppDbContext context, IAudiobookPathHelper audiobookPathHelper, IAudiobookFolderScanner audiobookFolderScanner,
        IAudiobookMetadataReader audiobookMetadataReader, IImageResizeHelper imageResizeHelper) : IAudiobookScanService
    {
        public static readonly int[] CoverSizes = [160, 600];

        public async Task ScanLibrary()
        {
            var root = audiobookPathHelper.GetRootPath();

            if (root == null)
            {
                return;
            }

            // A missing or empty folder is more likely an unmounted share than a deleted library, so nothing is removed
            if (!Directory.Exists(root))
            {
                Log.Warning($"[Audiobooks] The audiobooks folder {root} doesn't exist. Is it mounted?");
                return;
            }

            var folders = audiobookFolderScanner.FindBooks(root);
            var known = await context.Audiobooks.Select(x => new { x.Id, x.FolderPath, x.Signature }).ToDictionaryAsync(x => x.FolderPath);

            if (folders.Length == 0 && known.Count > 0)
            {
                Log.Warning($"[Audiobooks] No books found in {root}, so the {known.Count} already known are kept. Is it mounted?");
                return;
            }

            var changed = 0;

            foreach (var folder in folders)
            {
                var signature = Signature(folder);
                known.TryGetValue(folder.RelativePath, out var existing);

                if (existing?.Signature == signature)
                {
                    continue;
                }

                // One unreadable book shouldn't stop the rest from being scanned
                try
                {
                    if (await SaveBook(existing?.Id, folder, signature))
                    {
                        changed++;
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, $"[Audiobooks] Couldn't scan {folder.RelativePath}");
                    context.ChangeTracker.Clear();
                }
            }

            var found = folders.Select(x => x.RelativePath).ToHashSet();
            var goneIds = known.Values.Where(x => !found.Contains(x.FolderPath)).Select(x => x.Id).ToArray();
            var removed = goneIds.Length == 0 ? 0 : await context.Audiobooks.Where(x => goneIds.Contains(x.Id)).ExecuteDeleteAsync();

            Log.Information($"[Audiobooks] Scanned {folders.Length} books: {changed} added or updated, {removed} removed");
        }

        /// <summary>Adds or rereads one book. Files keep their ids where they keep their place, so queued parts still play</summary>
        private async Task<bool> SaveBook(int? existingId, AudiobookFolder folder, string signature)
        {
            var metadata = audiobookMetadataReader.Read(folder);

            if (metadata == null)
            {
                return false;
            }

            var now = DateTime.UtcNow;
            Audiobook book;

            if (existingId == null)
            {
                book = new Audiobook { FolderPath = folder.RelativePath, Title = metadata.Title, Signature = signature, AddedAt = now };
                await context.Audiobooks.AddAsync(book);
            }
            else
            {
                book = await context.Audiobooks.Include(x => x.Files).FirstAsync(x => x.Id == existingId);
                await context.AudiobookChapters.Where(x => x.AudiobookId == book.Id).ExecuteDeleteAsync();
                await context.AudiobookCovers.Where(x => x.AudiobookId == book.Id).ExecuteDeleteAsync();
            }

            book.Title = Truncate(metadata.Title, 500)!;
            book.Author = Truncate(metadata.Author, 500);
            book.Narrator = Truncate(metadata.Narrator, 500);
            book.Description = metadata.Description;
            book.Year = metadata.Year;
            book.DurationSeconds = metadata.Files.Sum(x => x.DurationSeconds);
            book.Signature = signature;
            book.ScannedAt = now;

            var files = book.Files.OrderBy(x => x.Index).ToList();

            for (var i = 0; i < metadata.Files.Length; i++)
            {
                var file = i < files.Count ? files[i] : null;
                var source = metadata.Files[i];

                if (file == null)
                {
                    file = new AudiobookFile { Index = i, RelativePath = source.RelativePath, Title = "", ContentType = source.ContentType };
                    book.Files.Add(file);
                }

                file.RelativePath = source.RelativePath;
                file.Title = Truncate(source.Title, 500)!;
                file.DurationSeconds = source.DurationSeconds;
                file.ContentType = source.ContentType;
                file.SizeBytes = source.SizeBytes;
            }

            foreach (var extra in files.Skip(metadata.Files.Length))
            {
                context.AudiobookFiles.Remove(extra);
            }

            book.Chapters = metadata.Chapters.Select((x, i) => new AudiobookChapter
            {
                Index = i,
                Title = Truncate(x.Title, 500)!,
                FileIndex = x.FileIndex,
                StartSeconds = x.StartSeconds,
                DurationSeconds = x.DurationSeconds
            }).ToList();

            await context.SaveChangesAsync();
            await SaveCovers(book.Id, metadata.Cover);
            return true;
        }

        private async Task SaveCovers(int audiobookId, byte[]? cover)
        {
            if (cover == null)
            {
                return;
            }

            foreach (var size in CoverSizes)
            {
                var resized = imageResizeHelper.ResizeToSquareJpeg(cover, size);

                if (resized == null)
                {
                    return;
                }

                await context.AudiobookCovers.AddAsync(new AudiobookCover { AudiobookId = audiobookId, Size = size, Data = resized, ContentType = "image/jpeg" });
            }

            await context.SaveChangesAsync();
        }

        /// <summary>Every file's path, size and change time (and the cover's path), hashed</summary>
        public static string Signature(AudiobookFolder folder)
        {
            var lines = folder.Files
                .Select(x => $"{x.RelativePath}|{x.SizeBytes.ToString(CultureInfo.InvariantCulture)}|{x.ModifiedAt.Ticks.ToString(CultureInfo.InvariantCulture)}")
                .Append(folder.CoverImagePath ?? "");

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));
        }

        private static string? Truncate(string? value, int length) => value == null || value.Length <= length ? value : value[..length];
    }
}
