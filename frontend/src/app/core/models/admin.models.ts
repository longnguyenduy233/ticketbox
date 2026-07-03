// Mirrors the backend admin dashboard contracts (TicketBox.Core.Admin).

export interface TicketTypeStats {
  ticketTypeId: string;
  name: string;
  price: number;
  total: number;
  remaining: number;
  reserved: number;
  sold: number;
  revenue: number;
}

export interface ActiveReservation {
  reservationId: string;
  userId: string;
  ticketTypeName: string;
  quantity: number;
  status: string;
  expiresAt: string;
}

export interface DashboardStats {
  totalTickets: number;
  remainingTickets: number;
  reservedTickets: number;
  soldTickets: number;
  totalRevenue: number;
  ticketTypes: TicketTypeStats[];
  activeReservations: ActiveReservation[];
}
