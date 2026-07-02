namespace TicketBox.Core.Common;

/// <summary>
/// Base type for all persisted entities. Exposes a <see cref="RowVersion"/> concurrency token
/// so Infrastructure can apply optimistic concurrency control (required by the reservation flow).
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // SQL Server rowversion used as an EF Core concurrency token to detect concurrent updates.
    public byte[]? RowVersion { get; set; }
}
