import { inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, map, of, switchMap } from 'rxjs';
import { EventService } from '../../core/services/event.service';
import { EventActions } from './event.actions';

// Loads event data from the API in response to loadEvent, mapping to success/failure actions.
export const loadEvent$ = createEffect(
  (actions$ = inject(Actions), service = inject(EventService)) =>
    actions$.pipe(
      ofType(EventActions.loadEvent),
      switchMap(() =>
        service.getEvent().pipe(
          map((event) => EventActions.loadEventSuccess({ event })),
          catchError((error) =>
            of(EventActions.loadEventFailure({ error: toErrorMessage(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

function toErrorMessage(error: unknown): string {
  if (error instanceof Error) {
    return error.message;
  }
  return 'Failed to load event.';
}
