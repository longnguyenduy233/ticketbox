namespace TicketBox.Core.Enums;

/// <summary>
/// High-level sale state shown on the landing page, derived from the sale start time and inventory.
/// </summary>
public enum BookingStatus
{
    // Sale start time is in the future.
    NotYetOpen = 0,

    // Sale is open and tickets remain.
    OnSale = 1,

    // Sale is open but no tickets remain across all types.
    SoldOut = 2,
}
