using Moq;
using Rabbithole.Domain.DTOs.Processes;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Loudness;
using Rabbithole.Domain.Interfaces.Helpers.Processes;

namespace Rabbithole.Tests.Helpers.Loudness
{
    [TestFixture]
    public class FfmpegLoudnessMeterTests
    {
        private Mock<IProcessRunner> _processRunner = null!;
        private FfmpegLoudnessMeter _meter = null!;
        private string? _path;
        private byte[]? _measured;

        [SetUp]
        public void SetUp()
        {
            _path = null;
            _measured = null;
            _processRunner = new Mock<IProcessRunner>();
            _meter = new FfmpegLoudnessMeter(_processRunner.Object);
        }

        private void FfmpegAnswers(int exitCode, string error)
        {
            _processRunner
                .Setup(x => x.Run("ffmpeg", It.IsAny<IReadOnlyList<string>>(), It.IsAny<TimeSpan>(), null))
                .Callback((string _, IReadOnlyList<string> arguments, TimeSpan _, Action<string>? _) => ReadFile(arguments))
                .ReturnsAsync(new ProcessResult { ExitCode = exitCode, Output = "", Error = error });
        }

        private void ReadFile(IReadOnlyList<string> arguments)
        {
            _path = arguments[arguments.ToList().IndexOf("-i") + 1];
            _measured = File.ReadAllBytes(_path);
        }

        [Test]
        public async Task Measure_ShouldGiveFfmpegTheAudioAndReadItsAnswer()
        {
            // Arrange
            FfmpegAnswers(0, "  Integrated loudness:\n    I:         -11.4 LUFS\n");
            using var audio = new MemoryStream([1, 2, 3]);

            // Act
            var loudness = await _meter.Measure(audio);

            // Assert
            Assert.That(loudness, Is.EqualTo(-11.4));
            Assert.That(_measured, Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(File.Exists(_path), Is.False, "The temporary file is deleted");
        }

        [Test]
        public async Task Measure_WhenItIsntAudio_ShouldReturnNull()
        {
            // Arrange
            FfmpegAnswers(1, "Invalid data found when processing input");
            using var audio = new MemoryStream([1]);

            // Act & Assert
            Assert.That(await _meter.Measure(audio), Is.Null);
        }

        [Test]
        public async Task Measure_WhenFfmpegIsMissing_ShouldThrowAndStillDeleteTheFile()
        {
            // Arrange
            _processRunner
                .Setup(x => x.Run("ffmpeg", It.IsAny<IReadOnlyList<string>>(), It.IsAny<TimeSpan>(), null))
                .Callback((string _, IReadOnlyList<string> arguments, TimeSpan _, Action<string>? _) => ReadFile(arguments))
                .ThrowsAsync(new ExternalServiceException("ffmpeg isn't installed"));
            using var audio = new MemoryStream([1]);

            // Act & Assert
            await Assert.ThrowsAsync<ExternalServiceException>(() => _meter.Measure(audio));
            Assert.That(File.Exists(_path), Is.False);
        }
    }
}
