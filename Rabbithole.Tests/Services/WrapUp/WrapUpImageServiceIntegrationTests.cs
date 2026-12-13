using Moq;
using Rabbithole.Domain.DTOs.Navidrome;
using Rabbithole.Domain.Helpers.Images;
using Rabbithole.Domain.Helpers.WrapUp;
using Rabbithole.Domain.Interfaces.Helpers.Navidrome;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Discover;
using Rabbithole.Domain.Services.WrapUp;
using Rabbithole.Tests.Infrastructure;
using SkiaSharp;
using MockFactory = Rabbithole.Tests.Infrastructure.MockFactory;

namespace Rabbithole.Tests.Services.WrapUp
{
    [TestFixture]
    public class WrapUpImageServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private static readonly DateTime _now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

        private Mock<INavidromeClient> _navidromeClient = null!;
        private EmbeddedFontProvider _fontProvider = null!;
        private WrapUpImageService _wrapUpImageService = null!;
        private int _userId;

        protected override async Task CustomSetUp()
        {
            _userId = (await TestDatabaseSeedHelper.SeedTestUser(DbContext)).Id;
            _navidromeClient = MockFactory.CreateNavidromeClient();
            _fontProvider = new EmbeddedFontProvider();

            // A library that finds nothing by name unless a test sets it up
            _navidromeClient.Setup(x => x.Search(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(new NavidromeSearchResult());

            var currentUserHelper = MockFactory.CreateCurrentUserHelper(_userId);
            var libraryService = new WrapUpLibraryService(_navidromeClient.Object, new LibraryMatchService(_navidromeClient.Object, currentUserHelper.Object), currentUserHelper.Object);
            var wrapUpService = new WrapUpService(new ListenHistoryService(DbContext, currentUserHelper.Object), new WrapUpStatsCalculator(), libraryService, MockFactory.CreateTimeProvider(_now).Object);
            var renderer = new WrapUpImageRenderer(_fontProvider, new RabbitholeLogoPainter());

            _wrapUpImageService = new WrapUpImageService(wrapUpService, _navidromeClient.Object, currentUserHelper.Object, renderer);
        }

        [TearDown]
        public void DisposeFonts()
        {
            _fontProvider.Dispose();
        }

        private static byte[] Cover()
        {
            using var surface = SKSurface.Create(new SKImageInfo(160, 160));
            surface.Canvas.Clear(SKColors.Teal);
            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }

        /// <summary>Songs in the library, each with its own cover, played fewer times the further down the list</summary>
        private async Task SeedLibrarySongs(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var id = $"s-{i}";
                _navidromeClient.Setup(x => x.GetSong(It.IsAny<NavidromeCredentials>(), id))
                    .ReturnsAsync(new NavidromeSong { Id = id, Title = $"Song {i}", Artist = "The Lowlands", CoverArt = $"cover-{i}", Duration = 180 });

                for (var play = 0; play < count - i; play++)
                {
                    await TestDatabaseSeedHelper.SeedListen(DbContext, _userId, new DateTime(2026, 3, 1).AddHours((i * 20) + play), $"Song {i}", songId: id);
                }
            }
        }

        [Test]
        public async Task GetShareImage_WhenNothingWasPlayed_ShouldReturnNotFound()
        {
            // Act
            var result = await _wrapUpImageService.GetShareImage(2026, "Europe/London");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("You haven't listened to anything in 2026"));
        }

        [Test]
        public async Task GetShareImage_ForAYearThatCantHaveAWrapUp_ShouldReturnBadRequest()
        {
            // Act
            var result = await _wrapUpImageService.GetShareImage(2030, "Europe/London");

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.BadRequest));
            Assert.That(result.Error, Is.EqualTo("There's no wrap-up for 2030"));
        }

        [Test]
        public async Task GetShareImage_ShouldReturnTheYearsImageAsAPng()
        {
            // Arrange
            await SeedLibrarySongs(2);

            // Act
            var result = await _wrapUpImageService.GetShareImage(2026, "Europe/London");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("image/png"));
            Assert.That(result.Value.FileName, Is.EqualTo("rabbithole-wrap-up-2026.png"));
            using var codec = SKCodec.Create(new MemoryStream(result.Value.Content));
            Assert.That(codec.EncodedFormat, Is.EqualTo(SKEncodedImageFormat.Png));
            Assert.That(codec.Info.Width, Is.EqualTo(1080));
            Assert.That(codec.Info.Height, Is.EqualTo(1920));
        }

        [Test]
        public async Task GetShareImage_ShouldDrawTheCoversOfTheTopFiveSongs()
        {
            // Arrange
            await SeedLibrarySongs(7);
            _navidromeClient.Setup(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), 160))
                .ReturnsAsync(() => new NavidromeBinaryResponse { Content = new MemoryStream(Cover()), ContentType = "image/png" });

            // Act
            var result = await _wrapUpImageService.GetShareImage(2026, "Europe/London");

            // Assert
            Assert.That(result.Success, Is.True);
            for (var i = 0; i < 5; i++)
            {
                var coverArtId = $"cover-{i}";
                _navidromeClient.Verify(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), coverArtId, 160), Times.Once);
            }
            _navidromeClient.Verify(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), "cover-5", It.IsAny<int>()), Times.Never);

            // The middle of the top song's cover
            using var bitmap = SKBitmap.Decode(result.Value.Content);
            Assert.That(bitmap.GetPixel(188, 1391), Is.EqualTo(SKColors.Teal));
        }

        [Test]
        public async Task GetShareImage_WhenNavidromeHasNoCover_ShouldStillDrawTheImage()
        {
            // Arrange
            await SeedLibrarySongs(1);
            _navidromeClient.Setup(x => x.GetCoverArt(It.IsAny<NavidromeCredentials>(), It.IsAny<string>(), It.IsAny<int>())).ReturnsAsync((NavidromeBinaryResponse?)null);

            // Act
            var result = await _wrapUpImageService.GetShareImage(2026, "Europe/London");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.Content, Is.Not.Empty);
        }
    }
}
