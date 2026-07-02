using TicketBox.Core.Entities;

namespace TicketBox.Core.Specifications;

/// <summary>
/// All ticket types, most expensive first (VIP → Premium → Standard), read-only.
/// Used for the landing page listing where no tracking is needed.
/// </summary>
public sealed class TicketTypesOrderedByPriceSpec : BaseSpecification<TicketType>
{
    public TicketTypesOrderedByPriceSpec()
    {
        ApplyOrderByDescending(t => t.Price);
        ApplyNoTracking();
    }
}
