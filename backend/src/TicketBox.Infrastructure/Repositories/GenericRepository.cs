using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Common;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Specifications;
using TicketBox.Infrastructure.Persistence;

namespace TicketBox.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IGenericRepository{T}"/>. Specification-based reads go
/// through <see cref="SpecificationEvaluator{T}"/>; writes are tracked and flushed on SaveChanges.
/// </summary>
public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity
{
    private readonly ApplicationDbContext _context;
    private readonly DbSet<T> _dbSet;

    public GenericRepository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _dbSet.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _dbSet.ToListAsync(cancellationToken);

    public async Task<T?> GetEntityWithSpecAsync(
        ISpecification<T> spec,
        CancellationToken cancellationToken = default) =>
        await ApplySpecification(spec).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<T>> ListAsync(
        ISpecification<T> spec,
        CancellationToken cancellationToken = default) =>
        await ApplySpecification(spec).ToListAsync(cancellationToken);

    public async Task<int> CountAsync(
        ISpecification<T> spec,
        CancellationToken cancellationToken = default)
    {
        // Count against the filter only; paging must not affect the total.
        var query = _dbSet.AsQueryable();
        if (spec.Criteria is not null)
        {
            query = query.Where(spec.Criteria);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        await _dbSet.AddAsync(entity, cancellationToken);

    public void Update(T entity) => _dbSet.Update(entity);

    public void Delete(T entity) => _dbSet.Remove(entity);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await _context.SaveChangesAsync(cancellationToken);

    private IQueryable<T> ApplySpecification(ISpecification<T> spec) =>
        SpecificationEvaluator<T>.GetQuery(_dbSet.AsQueryable(), spec);
}
