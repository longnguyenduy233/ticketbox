namespace TicketBox.Core.Events;

/// <summary>
/// Static concert metadata for the single-event scenario. Bound from configuration since the
/// data model tracks inventory (ticket types) rather than a full events table.
/// </summary>
public class EventInfo
{
    public const string SectionName = "Event";

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Venue { get; set; } = string.Empty;

    // When ticket sales open. Compared against UtcNow to derive the booking status.
    public DateTime SaleStartTimeUtc { get; set; }
}
