namespace TicketBox.Core.Exceptions;

/// <summary>
/// Not enough tickets remain to satisfy the requested quantity (includes sold-out). Maps to HTTP 409.
/// </summary>
public sealed class InsufficientInventoryException : DomainException
{
    public InsufficientInventoryException(string message) : base(message)
    {
    }

    public static InsufficientInventoryException SoldOut() =>
        new("Tickets Sold Out.");

    public static InsufficientInventoryException NotEnough(int requested, int remaining) =>
        new($"Insufficient Tickets. Requested {requested} but only {remaining} remain.");
}
