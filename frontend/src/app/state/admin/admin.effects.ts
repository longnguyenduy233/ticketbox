import { inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { HttpErrorResponse } from '@angular/common/http';
import { catchError, debounceTime, map, of, switchMap } from 'rxjs';
import { AdminService } from '../../core/services/admin.service';
import { EventActions } from '../event/event.actions';
import { RealtimeActions } from '../realtime/realtime.actions';
import { AdminActions } from './admin.actions';

export const loadDashboard$ = createEffect(
  (actions$ = inject(Actions), service = inject(AdminService)) =>
    actions$.pipe(
      ofType(AdminActions.loadDashboard),
      // switchMap cancels an in-flight request when a fresh reload arrives (e.g. rapid live events).
      switchMap(() =>
        service.getDashboard().pipe(
          map((stats) => AdminActions.loadDashboardSuccess({ stats })),
          catchError((error) =>
            of(AdminActions.loadDashboardFailure({ error: toErrorMessage(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

// Live refresh: any inventory/sale/expiry event re-fetches the snapshot. Debounced so a burst of
// realtime events collapses into a single reload.
export const refreshOnRealtime$ = createEffect(
  (actions$ = inject(Actions)) =>
    actions$.pipe(
      ofType(
        EventActions.inventoryUpdated,
        RealtimeActions.ticketSold,
        RealtimeActions.reservationExpired,
      ),
      debounceTime(400),
      map(() => AdminActions.loadDashboard()),
    ),
  { functional: true },
);

function toErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const message = (error.error as { message?: string } | null)?.message;
    return message ?? 'Failed to load dashboard.';
  }
  return 'Failed to load dashboard.';
}
