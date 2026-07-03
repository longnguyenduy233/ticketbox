import { createFeature, createReducer, on } from '@ngrx/store';
import { Reservation } from '../../core/models/reservation.models';
import { ReservationActions } from './reservation.actions';

export interface ReservationState {
  current: Reservation | null;
  loading: boolean;
  error: string | null;
}

export const initialReservationState: ReservationState = {
  current: null,
  loading: false,
  error: null,
};

export const reservationFeature = createFeature({
  name: 'reservation',
  reducer: createReducer(
    initialReservationState,
    on(
      ReservationActions.reserve,
      ReservationActions.loadReservation,
      (state): ReservationState => ({ ...state, loading: true, error: null }),
    ),
    on(
      ReservationActions.reserveSuccess,
      ReservationActions.loadReservationSuccess,
      (state, { reservation }): ReservationState => ({
        ...state,
        current: reservation,
        loading: false,
        error: null,
      }),
    ),
    on(
      ReservationActions.reserveFailure,
      ReservationActions.loadReservationFailure,
      (state, { error }): ReservationState => ({ ...state, loading: false, error }),
    ),
    on(ReservationActions.clearReservation, (): ReservationState => initialReservationState),
  ),
});

export const {
  name: reservationFeatureKey,
  reducer: reservationReducer,
  selectReservationState,
  selectCurrent,
  selectLoading,
  selectError,
} = reservationFeature;
