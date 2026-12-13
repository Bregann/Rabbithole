using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Helpers.Processes;

namespace Rabbithole.Tests.Helpers.Processes
{
    [TestFixture]
    public class ProcessRunnerTests
    {
        private readonly ProcessRunner _processRunner = new();

        [Test]
        public async Task Run_ShouldReturnTheOutputErrorAndExitCode()
        {
            // Arrange
            List<string> lines = [];

            // Act
            var result = await _processRunner.Run("sh", ["-c", "echo one; echo two; echo oops >&2; exit 3"], TimeSpan.FromSeconds(30), lines.Add);

            // Assert
            Assert.That(result.ExitCode, Is.EqualTo(3));
            Assert.That(result.Output, Is.EqualTo($"one{Environment.NewLine}two{Environment.NewLine}"));
            Assert.That(result.Error.Trim(), Is.EqualTo("oops"));
            Assert.That(lines, Is.EqualTo(new[] { "one", "two" }));
        }

        [Test]
        public async Task Run_ShouldPassArgumentsAsTheyAreWithoutAShell()
        {
            // Act
            var result = await _processRunner.Run("echo", ["$HOME; rm -rf /", "two words"], TimeSpan.FromSeconds(30));

            // Assert
            Assert.That(result.Output.Trim(), Is.EqualTo("$HOME; rm -rf / two words"));
        }

        [Test]
        public async System.Threading.Tasks.Task Run_WhenTheProgramIsMissing_ShouldThrowExternalServiceException()
        {
            // Act & Assert
            var ex = await Assert.ThrowsAsync<ExternalServiceException>(() => _processRunner.Run("rabbithole-no-such-program", [], TimeSpan.FromSeconds(30)));
            Assert.That(ex.Message, Is.EqualTo("rabbithole-no-such-program isn't installed"));
        }

        [Test]
        public async System.Threading.Tasks.Task Run_WhenItRunsTooLong_ShouldStopItAndThrowExternalServiceException()
        {
            await
                        // Act & Assert
                        Assert.ThrowsAsync<ExternalServiceException>(() => _processRunner.Run("sleep", ["30"], TimeSpan.FromMilliseconds(300)));
        }
    }
}
