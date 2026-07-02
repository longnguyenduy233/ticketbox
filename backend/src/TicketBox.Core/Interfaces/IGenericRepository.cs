using TicketBox.Core.Common;
using TicketBox.Core.Specifications;

namespace TicketBox.Core.Interfaces;

/// <summary>
/// Generic persistence abstraction over an aggregate/entity. Query-shaping is delegated to
/// <see cref="ISpecification{T}"/> so callers stay decoupled from EF Core.
/// Add/Update/Delete only track changes; call <see cref="SaveChangesAsync"/> to persist,
/// which lets a caller batch multiple operations into one transaction.
/// </summary>
public interface IGenericRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    // Single entity matching a specification (e.g. by id with includes), or null.
    Task<T?> GetEntityWithSpecAsync(ISpecification<T> spec, CancellationToken cancellationToken = default);

    // All entities matching a specification (filter/includes/sort/paging applied).
    Task<IReadOnlyList<T>> ListAsync(ISpecification<T> spec, CancellationToken cancellationToken = default);

    // Count that honors the spec's filter but ignores paging (useful for total counts).
    Task<int> CountAsync(ISpecification<T> spec, CancellationToken cancellationToken = default);

    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    void Update(T entity);

    void Delete(T entity);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
