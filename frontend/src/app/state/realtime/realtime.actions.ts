import { createActionGroup, emptyProps, props } from '@ngrx/store';

export const RealtimeActions = createActionGroup({
  source: 'Realtime',
  events: {
    // Reflect the SignalR connection lifecycle for an optional live/offline indicator.
    Connected: emptyProps(),
    Reconnecting: emptyProps(),
    Disconnected: emptyProps(),

    // Sales events pushed from the hub; consumed by the admin dashboard for live refresh.
    'Ticket Sold': props<{ ticketTypeId: string; soldQuantity: number }>(),
    'Reservation Expired': props<{ reservationId: string }>(),
  },
});
