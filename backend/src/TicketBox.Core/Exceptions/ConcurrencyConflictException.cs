namespace TicketBox.Core.Exceptions;

/// <summary>
/// A concurrent update could not be resolved after retries (optimistic concurrency). Maps to HTTP 409.
/// </summary>
public sealed class ConcurrencyConflictException : DomainException
{
    public ConcurrencyConflictException(string message) : base(message)
    {
    }
}
