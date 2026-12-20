using Moq;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Stations;
using Rabbithole.Domain.Results;
using Rabbithole.Domain.Services.Stations;
using Rabbithole.Tests.Infrastructure;

namespace Rabbithole.Tests.Services.Stations
{
    [TestFixture]
    public class StationClipMediaServiceIntegrationTests : DatabaseIntegrationTestBase
    {
        private Mock<IStationClipGenerationService> _generationService = null!;
        private StationClipMediaService _service = null!;

        protected override Task CustomSetUp()
        {
            _generationService = new Mock<IStationClipGenerationService>();
            _service = new StationClipMediaService(DbContext, _generationService.Object, TimeProvider.System);
            return Task.CompletedTask;
        }

        private static async Task<byte[]> Read(Stream stream)
        {
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            await stream.DisposeAsync();
            return copy.ToArray();
        }

        [Test]
        public async Task StreamClip_WhenReady_ShouldStreamItsAudio()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, audio: [1, 2, 3]);

            // Act
            var result = await _service.StreamClip(clip.Id, null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.ContentType, Is.EqualTo("audio/mpeg"));
            Assert.That(result.Value.ContentLength, Is.EqualTo(3));
            Assert.That(result.Value.IsPartial, Is.False);
            Assert.That(await Read(result.Value.Content), Is.EqualTo(new byte[] { 1, 2, 3 }));
            _generationService.Verify(x => x.GenerateClip(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task StreamClip_WithARange_ShouldStreamThatPart()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, audio: [1, 2, 3, 4, 5]);

            // Act
            var result = await _service.StreamClip(clip.Id, "bytes=3-");

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value.IsPartial, Is.True);
            Assert.That(result.Value.ContentRange, Is.EqualTo("bytes 3-4/5"));
            Assert.That(await Read(result.Value.Content), Is.EqualTo(new byte[] { 4, 5 }));
        }

        [Test]
        public async Task StreamClip_WhenNotMadeYet_ShouldMakeItThenStreamIt()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);
            _generationService.Setup(x => x.GenerateClip(clip.Id)).ReturnsAsync(() =>
            {
                DbContext.StationClipAudio.Add(new() { StationClipId = clip.Id, Data = [7, 7], ContentType = "audio/mpeg" });
                DbContext.SaveChanges();
                return true;
            });

            // Act
            var result = await _service.StreamClip(clip.Id, null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await Read(result.Value.Content), Is.EqualTo(new byte[] { 7, 7 }));
        }

        [Test]
        public async Task StreamClip_WhenItCantBeMade_ShouldPlayAnotherReadyClipInTheSameVoice()
        {
            // Arrange
            await TestDatabaseSeedHelper.SeedStationClip(DbContext, voiceId: "other-voice", audio: [6]);
            await TestDatabaseSeedHelper.SeedStationClip(DbContext, StationSegment.TimeCheck, "morning", audio: [5]);
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);
            _generationService.Setup(x => x.GenerateClip(clip.Id)).ReturnsAsync(() =>
            {
                DbContext.StationClips.Remove(DbContext.StationClips.Find(clip.Id)!);
                DbContext.SaveChanges();
                return false;
            });

            // Act
            var result = await _service.StreamClip(clip.Id, null);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(await Read(result.Value.Content), Is.EqualTo(new byte[] { 5 }));
        }

        [Test]
        public async Task StreamClip_WhenNothingElseIsReady_ShouldReturnNotFound()
        {
            // Arrange
            var clip = await TestDatabaseSeedHelper.SeedStationClip(DbContext, status: StationClipStatus.Pending, text: null);
            _generationService.Setup(x => x.GenerateClip(clip.Id)).ReturnsAsync(false);

            // Act
            var result = await _service.StreamClip(clip.Id, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("The host has lost their voice"));
        }

        [Test]
        public async Task StreamClip_WhenTheClipDoesntExist_ShouldReturnNotFound()
        {
            // Act
            var result = await _service.StreamClip(999, null);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorType, Is.EqualTo(ResultErrorType.NotFound));
            Assert.That(result.Error, Is.EqualTo("The host has lost their voice"));
        }
    }
}
