namespace Rabbithole.Domain.DTOs.Processes
{
    /// <summary>How a command-line program finished</summary>
    public class ProcessResult
    {
        public required int ExitCode { get; init; }
        public required string Output { get; init; }
        public required string Error { get; init; }
    }
}
