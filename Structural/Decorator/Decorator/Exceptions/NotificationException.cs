namespace Decorator.Exceptions
{
    /// <summary>The notification itself is invalid. Retrying the same request will fail the same way.</summary>
    public class NotificationException : Exception
    {
        public NotificationException(string message)
            : base(message)
        {
        }

        public NotificationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
