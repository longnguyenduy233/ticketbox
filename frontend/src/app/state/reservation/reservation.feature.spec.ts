import { Reservation } from '../../core/models/reservation.models';
import { ReservationActions } from './reservation.actions';
import {
  initialReservationState,
  reservationReducer,
  selectCurrent,
  selectError,
  selectLoading,
} from './reservation.feature';

const sampleReservation: Reservation = {
  reservationId: 'r1',
  userId: 'u1',
  ticketTypeId: 't1',
  ticketTypeName: 'VIP',
  quantity: 2,
  unitPrice: 2000000,
  totalPrice: 4000000,
  status: 'Reserved',
  reservedAt: '2026-06-01T00:00:00Z',
  expiresAt: '2026-06-01T00:05:00Z',
};

describe('reservationReducer', () => {
  it('sets loading and clears error on reserve', () => {
    const state = reservationReducer(
      { ...initialReservationState, error: 'old' },
      ReservationActions.reserve({ request: { ticketTypeId: 't1', quantity: 2 } }),
    );
    expect(state.loading).toBe(true);
    expect(state.error).toBeNull();
  });

  it('stores the reservation and clears loading on reserveSuccess', () => {
    const state = reservationReducer(
      { ...initialReservationState, loading: true },
      ReservationActions.reserveSuccess({ reservation: sampleReservation }),
    );
    expect(state.loading).toBe(false);
    expect(state.current).toEqual(sampleReservation);
  });

  it('stores the error and clears loading on reserveFailure', () => {
    const state = reservationReducer(
      { ...initialReservationState, loading: true },
      ReservationActions.reserveFailure({ error: 'Sold out' }),
    );
    expect(state.loading).toBe(false);
    expect(state.error).toBe('Sold out');
  });

  it('resets to initial state on clearReservation', () => {
    const state = reservationReducer(
      { current: sampleReservation, loading: false, error: null },
      ReservationActions.clearReservation(),
    );
    expect(state).toEqual(initialReservationState);
  });
});

describe('reservation selectors', () => {
  const rootState = {
    reservation: { current: sampleReservation, loading: true, error: 'x' },
  };

  it('selectCurrent returns the reservation', () => {
    expect(selectCurrent(rootState)).toEqual(sampleReservation);
  });

  it('selectLoading returns the loading flag', () => {
    expect(selectLoading(rootState)).toBe(true);
  });

  it('selectError returns the error', () => {
    expect(selectError(rootState)).toBe('x');
  });
});
