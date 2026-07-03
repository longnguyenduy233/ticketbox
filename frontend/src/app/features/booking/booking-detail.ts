import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { Store } from '@ngrx/store';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatToolbarModule } from '@angular/material/toolbar';
import { LoadingSpinner } from 'shared-ui';
import { ReservationActions } from '../../state/reservation/reservation.actions';
import {
  selectCurrent,
  selectError,
  selectLoading,
} from '../../state/reservation/reservation.feature';

/**
 * Reservation detail / checkout landing. Reads the reservation created on the booking screen,
 * or loads it by id on a direct visit/refresh. The countdown timer (Phase 8) and payment
 * (Phase 10) will build on this page.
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

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    // Fetch only when we don't already hold this reservation (e.g. page refresh / deep link).
    if (id && this.reservation()?.reservationId !== id) {
      this.store.dispatch(ReservationActions.loadReservation({ reservationId: id }));
    }
  }
}
