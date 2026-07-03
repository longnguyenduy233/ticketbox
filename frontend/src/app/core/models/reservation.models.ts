// Mirrors the backend reservation contracts (TicketBox.Core.Reservations).

export interface ReserveTicketRequest {
  ticketTypeId: string;
  quantity: number;
}

export interface Reservation {
  reservationId: string;
  userId: string;
  ticketTypeId: string;
  ticketTypeName: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
  status: string;
  reservedAt: string;
  expiresAt: string;
}
