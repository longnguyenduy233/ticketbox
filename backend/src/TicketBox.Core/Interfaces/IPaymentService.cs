using TicketBox.Core.Payments;

namespace TicketBox.Core.Interfaces;

/// <summary>
/// Payment (simulation) workflow: finalizes a reservation into an order. Payment only succeeds
/// while the reservation exists, belongs to the caller, and has not expired. Implementations must
/// be idempotent — paying the same reservation twice yields the same order, never a duplicate.
/// </summary>
public interface IPaymentService
{
    Task<PaymentResult> PayAsync(
        CreatePaymentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<PaymentResult?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
}
