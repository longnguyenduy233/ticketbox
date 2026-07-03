import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { HttpErrorResponse } from '@angular/common/http';
import { catchError, map, of, switchMap, tap } from 'rxjs';
import { PaymentService } from '../../core/services/payment.service';
import { PaymentActions } from './payment.actions';

export const pay$ = createEffect(
  (actions$ = inject(Actions), service = inject(PaymentService)) =>
    actions$.pipe(
      ofType(PaymentActions.pay),
      switchMap(({ request }) =>
        service.pay(request).pipe(
          map((order) => PaymentActions.paySuccess({ order })),
          catchError((error) => of(PaymentActions.payFailure({ error: toErrorMessage(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const loadOrder$ = createEffect(
  (actions$ = inject(Actions), service = inject(PaymentService)) =>
    actions$.pipe(
      ofType(PaymentActions.loadOrder),
      switchMap(({ orderId }) =>
        service.getById(orderId).pipe(
          map((order) => PaymentActions.loadOrderSuccess({ order })),
          catchError((error) =>
            of(PaymentActions.loadOrderFailure({ error: toErrorMessage(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

// On a successful payment, move to the booking success page for that order.
export const paySuccessRedirect$ = createEffect(
  (actions$ = inject(Actions), router = inject(Router)) =>
    actions$.pipe(
      ofType(PaymentActions.paySuccess),
      tap(({ order }) => router.navigate(['/booking/success', order.orderId])),
    ),
  { functional: true, dispatch: false },
);

// Prefer the server's user-facing message (expired, ownership, etc.) when present.
function toErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const message = (error.error as { message?: string } | null)?.message;
    return message ?? 'Payment failed. Please try again.';
  }
  return 'Payment failed. Please try again.';
}
