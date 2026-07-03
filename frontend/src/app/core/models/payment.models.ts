// Mirrors the backend payment contracts (TicketBox.Core.Payments).

export interface CreatePaymentRequest {
  reservationId: string;
}

export interface Order {
  orderId: string;
  reservationId: string;
  ticketTypeId: string;
  ticketTypeName: string;
  quantity: number;
  totalAmount: number;
  paymentStatus: string;
  purchasedAt: string;
}
