namespace TicketBox.Core.Exceptions;

/// <summary>Request violated a business/input rule (e.g. invalid quantity). Maps to HTTP 400.</summary>
public sealed class ValidationException : DomainException
{
    public ValidationException(string message) : base(message)
    {
    }
}
