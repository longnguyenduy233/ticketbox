import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';

/**
 * Surfaces a snackbar for *unexpected* failures only: network errors (status 0) and server errors
 * (5xx). Domain 4xx responses (sold out, expired, validation, ownership) carry user-friendly
 * messages that features already render inline, so they are passed through untouched to avoid
 * double-notifying. The error is always re-thrown so effects/components can still react.
 */
export const errorNotificationInterceptor: HttpInterceptorFn = (req, next) => {
  const snackBar = inject(MatSnackBar);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && (error.status === 0 || error.status >= 500)) {
        const message =
          error.status === 0
            ? 'Network error. Please check your connection and try again.'
            : 'Something went wrong on our end. Please try again shortly.';
        snackBar.open(message, 'Dismiss', { duration: 5000 });
      }
      return throwError(() => error);
    }),
  );
};
