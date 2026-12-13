using Rabbithole.Domain.DTOs.Processes;

namespace Rabbithole.Domain.Interfaces.Helpers.Processes
{
    public interface IProcessRunner
    {
        /// <summary>
        /// Runs a program with the given arguments (passed as-is, never through a shell) and waits for it. Each line it
        /// writes to standard output also goes to <paramref name="onOutputLine"/> as it arrives.
        /// </summary>
        /// <exception cref="Exceptions.ExternalServiceException">The program isn't installed, or ran past the timeout</exception>
        Task<ProcessResult> Run(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, Action<string>? onOutputLine = null);
    }
}
