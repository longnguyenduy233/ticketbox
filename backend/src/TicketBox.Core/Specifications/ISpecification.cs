using System.Linq.Expressions;

namespace TicketBox.Core.Specifications;

/// <summary>
/// Encapsulates a query (filter, includes, ordering, paging) so query logic lives in the domain
/// layer and can be composed/reused instead of leaking EF queries across the codebase.
/// </summary>
public interface ISpecification<T>
{
    // WHERE clause; null means no filtering.
    Expression<Func<T, bool>>? Criteria { get; }

    // Eager-loaded navigations expressed as lambdas.
    List<Expression<Func<T, object>>> Includes { get; }

    // Eager-loaded navigations expressed as strings (supports ThenInclude paths).
    List<string> IncludeStrings { get; }

    Expression<Func<T, object>>? OrderBy { get; }

    Expression<Func<T, object>>? OrderByDescending { get; }

    int Take { get; }

    int Skip { get; }

    bool IsPagingEnabled { get; }

    // When true the query runs without change tracking (read-only, faster).
    bool AsNoTracking { get; }
}
