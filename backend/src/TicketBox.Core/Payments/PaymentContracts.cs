namespace TicketBox.Core.Payments;

/// <summary>Request to pay for (finalize) an existing reservation.</summary>
public record CreatePaymentRequest(Guid ReservationId);

/// <summary>The completed order returned after a successful (or already-completed) payment.</summary>
public record PaymentResult(
    Guid OrderId,
    Guid ReservationId,
    Guid TicketTypeId,
    string TicketTypeName,
    int Quantity,
    decimal TotalAmount,
    string PaymentStatus,
    DateTime PurchasedAt);
