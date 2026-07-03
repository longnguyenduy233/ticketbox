// Mirrors the backend GET /api/events contract (TicketBox.Core.Events.EventSummary).

export type BookingStatus = 'NotYetOpen' | 'OnSale' | 'SoldOut';

export interface TicketTypeSummary {
  id: string;
  name: string;
  price: number;
  totalQuantity: number;
  remainingQuantity: number;
}

export interface EventSummary {
  title: string;
  description: string;
  venue: string;
  saleStartTimeUtc: string;
  bookingStatus: BookingStatus;
  totalTickets: number;
  remainingTickets: number;
  ticketTypes: TicketTypeSummary[];
}
