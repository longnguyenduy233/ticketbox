using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Common;
using TicketBox.Core.Specifications;

namespace TicketBox.Infrastructure.Persistence;

/// <summary>
/// Translates an <see cref="ISpecification{T}"/> into an EF Core <see cref="IQueryable{T}"/> by
/// applying filtering, includes, sorting, no-tracking, and (optionally) paging in a fixed order.
/// </summary>
public static class SpecificationEvaluator<T> where T : BaseEntity
{
    public static IQueryable<T> GetQuery(IQueryable<T> inputQuery, ISpecification<T> spec)
    {
        var query = inputQuery;

        if (spec.Criteria is not null)
        {
            query = query.Where(spec.Criteria);
        }

        // Ordering is applied before paging so Skip/Take operate over a stable sequence.
        if (spec.OrderBy is not null)
        {
            query = query.OrderBy(spec.OrderBy);
        }
        else if (spec.OrderByDescending is not null)
        {
            query = query.OrderByDescending(spec.OrderByDescending);
        }

        if (spec.IsPagingEnabled)
        {
            query = query.Skip(spec.Skip).Take(spec.Take);
        }

        // Eager-load navigations declared via lambdas and via string paths (ThenInclude support).
        query = spec.Includes.Aggregate(query, (current, include) => current.Include(include));
        query = spec.IncludeStrings.Aggregate(query, (current, include) => current.Include(include));

        if (spec.AsNoTracking)
        {
            query = query.AsNoTracking();
        }

        return query;
    }
}
