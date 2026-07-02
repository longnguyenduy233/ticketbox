using TicketBox.Core.Entities;
using TicketBox.Core.Specifications;

namespace TicketBox.UnitTests.Repositories;

// Concrete specs used to exercise filtering, sorting, and paging in the evaluator/repository.
internal sealed class TicketTypesWithMinRemainingSpec : BaseSpecification<TicketType>
{
    public TicketTypesWithMinRemainingSpec(int minRemaining)
        : base(t => t.RemainingQuantity >= minRemaining)
    {
        // Cheapest first so ordering is observable in assertions.
        ApplyOrderBy(t => t.Price);
    }
}

internal sealed class PagedTicketTypesSpec : BaseSpecification<TicketType>
{
    public PagedTicketTypesSpec(int skip, int take)
    {
        ApplyOrderBy(t => t.Price);
        ApplyPaging(skip, take);
    }
}

// Exercises eager-loading of a navigation via the Includes list.
internal sealed class ReservationsForUserSpec : BaseSpecification<Reservation>
{
    public ReservationsForUserSpec(Guid userId)
        : base(r => r.UserId == userId)
    {
        AddInclude(r => r.TicketType!);
    }
}
