import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { Reservation, ReserveTicketRequest } from '../../core/models/reservation.models';

export const ReservationActions = createActionGroup({
  source: 'Reservation',
  events: {
    Reserve: props<{ request: ReserveTicketRequest }>(),
    'Reserve Success': props<{ reservation: Reservation }>(),
    'Reserve Failure': props<{ error: string }>(),

    // Load an existing reservation (e.g. when landing directly on the detail page).
    'Load Reservation': props<{ reservationId: string }>(),
    'Load Reservation Success': props<{ reservation: Reservation }>(),
    'Load Reservation Failure': props<{ error: string }>(),

    'Clear Reservation': emptyProps(),
  },
});
