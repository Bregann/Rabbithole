namespace Rabbithole.Domain.Extensions
{
    public static class StringLengthExtensions
    {
        /// <summary>The text cut to fit a column of the given length; text from other services can be longer than ours</summary>
        public static string Truncate(this string value, int maxLength)
        {
            return value.Length <= maxLength ? value : value[..maxLength];
        }
    }
}
