import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { HttpErrorResponse } from '@angular/common/http';
import { catchError, map, of, switchMap, tap } from 'rxjs';
import { ReservationService } from '../../core/services/reservation.service';
import { ReservationActions } from './reservation.actions';

export const reserve$ = createEffect(
  (actions$ = inject(Actions), service = inject(ReservationService)) =>
    actions$.pipe(
      ofType(ReservationActions.reserve),
      switchMap(({ request }) =>
        service.reserve(request).pipe(
          map((reservation) => ReservationActions.reserveSuccess({ reservation })),
          catchError((error) =>
            of(ReservationActions.reserveFailure({ error: toErrorMessage(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

export const loadReservation$ = createEffect(
  (actions$ = inject(Actions), service = inject(ReservationService)) =>
    actions$.pipe(
      ofType(ReservationActions.loadReservation),
      switchMap(({ reservationId }) =>
        service.getById(reservationId).pipe(
          map((reservation) => ReservationActions.loadReservationSuccess({ reservation })),
          catchError((error) =>
            of(ReservationActions.loadReservationFailure({ error: toErrorMessage(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

// On a successful reservation, move the user to the reservation detail (checkout) page.
export const reserveSuccessRedirect$ = createEffect(
  (actions$ = inject(Actions), router = inject(Router)) =>
    actions$.pipe(
      ofType(ReservationActions.reserveSuccess),
      tap(({ reservation }) => router.navigate(['/booking', reservation.reservationId])),
    ),
  { functional: true, dispatch: false },
);

// Prefer the server's user-facing message (sold out, insufficient, etc.) when present.
function toErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const message = (error.error as { message?: string } | null)?.message;
    return message ?? 'Failed to reserve tickets. Please try again.';
  }
  return 'Failed to reserve tickets. Please try again.';
}
