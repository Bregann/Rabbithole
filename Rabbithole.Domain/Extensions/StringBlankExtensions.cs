namespace Rabbithole.Domain.Extensions
{
    public static class StringBlankExtensions
    {
        /// <summary>The text trimmed, or null when there's nothing in it but whitespace, so blank values read as missing</summary>
        public static string? TrimToNull(this string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
