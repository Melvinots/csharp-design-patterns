namespace Decorator.Exceptions
{
    /// <summary>The provider is temporarily unavailable. This is the only failure worth retrying.</summary>
    public class NotificationUnavailableException : Exception
    {
        public NotificationUnavailableException(string message)
            : base(message)
        {
        }

        public NotificationUnavailableException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
