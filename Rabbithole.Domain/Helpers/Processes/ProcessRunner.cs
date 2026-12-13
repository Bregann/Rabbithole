using Rabbithole.Domain.DTOs.Processes;
using Rabbithole.Domain.Exceptions;
using Rabbithole.Domain.Interfaces.Helpers.Processes;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Rabbithole.Domain.Helpers.Processes
{
    public class ProcessRunner : IProcessRunner
    {
        public async Task<ProcessResult> Run(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, Action<string>? onOutputLine = null)
        {
            var startInfo = new ProcessStartInfo(fileName)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = new Process { StartInfo = startInfo };
            var output = new StringBuilder();
            var error = new StringBuilder();

            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data == null)
                {
                    return;
                }

                lock (output)
                {
                    output.AppendLine(e.Data);
                }

                onOutputLine?.Invoke(e.Data);
            };

            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    lock (error)
                    {
                        error.AppendLine(e.Data);
                    }
                }
            };

            try
            {
                process.Start();
            }
            catch (Win32Exception ex)
            {
                throw new ExternalServiceException($"{fileName} isn't installed", ex);
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            using var cancellation = new CancellationTokenSource(timeout);

            try
            {
                await process.WaitForExitAsync(cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                throw new ExternalServiceException($"{fileName} took longer than {timeout.TotalMinutes:0.#} minutes");
            }

            // WaitForExitAsync also waits for the output to be read to the end
            return new ProcessResult
            {
                ExitCode = process.ExitCode,
                Output = output.ToString(),
                Error = error.ToString()
            };
        }
    }
}
