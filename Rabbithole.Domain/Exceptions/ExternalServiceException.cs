namespace Rabbithole.Domain.Exceptions
{
    /// <summary>
    /// An upstream service (Navidrome) couldn't be reached or answered with something we can't use.
    /// Not a user error, so it isn't a Result: it becomes a generic 500.
    /// </summary>
    public class ExternalServiceException : Exception
    {
        public ExternalServiceException(string message) : base(message)
        {
        }

        public ExternalServiceException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
