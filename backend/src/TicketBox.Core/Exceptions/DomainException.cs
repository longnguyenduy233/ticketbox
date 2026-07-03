namespace TicketBox.Core.Exceptions;

/// <summary>
/// Base for expected, business-rule failures. The API maps these to specific HTTP status codes,
/// and their <see cref="System.Exception.Message"/> is safe to surface to clients.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message)
    {
    }
}
