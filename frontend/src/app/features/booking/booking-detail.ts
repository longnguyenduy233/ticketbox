import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { Store } from '@ngrx/store';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatToolbarModule } from '@angular/material/toolbar';
import { CountdownTimer, LoadingSpinner } from 'shared-ui';
import { ReservationActions } from '../../state/reservation/reservation.actions';
import {
  selectCurrent,
  selectError,
  selectLoading,
} from '../../state/reservation/reservation.feature';
import { PaymentActions } from '../../state/payment/payment.actions';
import {
  selectError as selectPaymentError,
  selectLoading as selectPaymentLoading,
} from '../../state/payment/payment.feature';

/**
 * Reservation detail / checkout landing. Reads the reservation created on the booking screen,
 * or loads it by id on a direct visit/refresh. Shows a live countdown to expiry; once the hold
 * lapses the payment action is disabled. Payment itself arrives in Phase 10.
 */
@Component({
  selector: 'app-booking-detail',
  standalone: true,
  imports: [
    RouterLink,
    CurrencyPipe,
    DatePipe,
    MatButtonModule,
    MatCardModule,
    MatToolbarModule,
    CountdownTimer,
    LoadingSpinner,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './booking-detail.html',
  styleUrl: './booking.scss',
})
export class BookingDetail implements OnInit {
  private readonly store = inject(Store);
  private readonly route = inject(ActivatedRoute);

  protected readonly reservation = this.store.selectSignal(selectCurrent);
  protected readonly loading = this.store.selectSignal(selectLoading);
  protected readonly error = this.store.selectSignal(selectError);
  protected readonly paying = this.store.selectSignal(selectPaymentLoading);
  protected readonly paymentError = this.store.selectSignal(selectPaymentError);

  // Flipped by the countdown when the hold window elapses.
  private readonly timedOut = signal(false);

  // Expired if the countdown fired or the server already marked it expired (Phase 9 worker).
  protected readonly expired = computed(
    () => this.timedOut() || this.reservation()?.status === 'Expired',
  );

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    // Fetch only when we don't already hold this reservation (e.g. page refresh / deep link).
    if (id && this.reservation()?.reservationId !== id) {
      this.store.dispatch(ReservationActions.loadReservation({ reservationId: id }));
    }
  }

  protected onExpired(): void {
    this.timedOut.set(true);
  }

  protected pay(): void {
    const reservation = this.reservation();
    if (!reservation || this.expired() || this.paying()) {
      return;
    }

    this.store.dispatch(
      PaymentActions.pay({ request: { reservationId: reservation.reservationId } }),
    );
  }
}
