using ATL;
using Rabbithole.Domain.Helpers.Audiobooks;
using Rabbithole.Domain.MockNavidrome;
using SkiaSharp;

namespace Rabbithole.Domain.MockAudiobooks
{
    /// <summary>
    /// A small audiobooks folder for DEBUG, written to the temp folder so the real scanner reads it: a book with one file per
    /// chapter and tags, a single-file book with chapter marks, and an untagged book split into CD folders with a cover.jpg
    /// </summary>
    public static class MockAudiobookLibrary
    {
        public static string Create()
        {
            var root = Path.Combine(Path.GetTempPath(), "rabbithole-mock-audiobooks");

            if (Directory.Exists(root))
            {
                return root;
            }

            var lanternCover = Cover("LK", "#3B2F4A", "#F2B880");
            string[] lanternChapters = ["Arrival", "The Keeper's Log", "A Storm from the West", "Morning"];
            for (var i = 0; i < lanternChapters.Length; i++)
            {
                WriteBook(root, $"Ada Wren/The Lantern Keeper/{i + 1:00} - {lanternChapters[i]}.wav", 90 + (i * 20), track =>
                {
                    track.Title = lanternChapters[i];
                    track.Album = "The Lantern Keeper";
                    track.Artist = "Ada Wren";
                    track.Composer = "Tom Hale";
                    track.Year = 2021;
                    track.Description = "A lighthouse keeper on a remote island keeps a log of the strange lights she sees out at sea.";
                    track.EmbeddedPictures.Add(PictureInfo.fromBinaryData(lanternCover, PictureInfo.PIC_TYPE.Front));
                });
            }

            WriteBook(root, "Juno Grey/Small Hours.wav", 360, track =>
            {
                track.Title = "Small Hours";
                track.Album = "Small Hours";
                track.Artist = "Juno Grey";
                track.Composer = "Juno Grey";
                track.Description = "Short stories set between midnight and dawn.";
                track.Chapters = [new ChapterInfo(0, "Opening Credits"), new ChapterInfo(20_000, "The Night Bus"), new ChapterInfo(110_000, "Bakery Lights"),
                    new ChapterInfo(200_000, "The Lock Keeper"), new ChapterInfo(290_000, "Dawn")];
                track.EmbeddedPictures.Add(PictureInfo.fromBinaryData(Cover("SH", "#1E2A3A", "#9FC5E8"), PictureInfo.PIC_TYPE.Front));
            });

            // No tags at all: the title and author come from the folders
            WriteBook(root, "The Tall Pines/Notes from the Hill/CD 1/Track 1.wav", 80, null);
            WriteBook(root, "The Tall Pines/Notes from the Hill/CD 1/Track 2.wav", 70, null);
            WriteBook(root, "The Tall Pines/Notes from the Hill/CD 2/Track 1.wav", 75, null);
            File.WriteAllBytes(Path.Combine(root, "The Tall Pines", "Notes from the Hill", "cover.jpg"), Cover("NH", "#2F3D2A", "#C8D6A0"));

            return root;
        }

        private static void WriteBook(string root, string relativePath, int seconds, Action<Track>? tag)
        {
            var path = Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, MockMedia.SongWav(relativePath, seconds));

            if (tag != null)
            {
                var track = new Track(path, AudioTagReader.ReadOptions);
                tag(track);
                track.Save();
            }
        }

        /// <summary>A flat colour, a soft disc and the book's initials, like the other mocks' covers</summary>
        private static byte[] Cover(string initials, string background, string glow)
        {
            const int Size = 600;
            using var surface = SKSurface.Create(new SKImageInfo(Size, Size));
            var canvas = surface.Canvas;
            canvas.Clear(SKColor.Parse(background));

            using var disc = new SKPaint { Color = SKColor.Parse(glow), IsAntialias = true };
            canvas.DrawCircle(Size * 0.3f, Size * 0.34f, Size * 0.2f, disc);

            using var font = new SKFont(SKTypeface.Default, Size * 0.2f);
            using var ink = new SKPaint { Color = SKColors.White.WithAlpha(230), IsAntialias = true };
            canvas.DrawText(initials, Size * 0.08f, Size * 0.9f, SKTextAlign.Left, font, ink);

            using var image = surface.Snapshot();
            using var jpeg = image.Encode(SKEncodedImageFormat.Jpeg, 90);
            return jpeg.ToArray();
        }
    }
}
