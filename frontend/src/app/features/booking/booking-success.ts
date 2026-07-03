import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { Store } from '@ngrx/store';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatToolbarModule } from '@angular/material/toolbar';
import { LoadingSpinner } from 'shared-ui';
import { PaymentActions } from '../../state/payment/payment.actions';
import { selectError, selectLoading, selectOrder } from '../../state/payment/payment.feature';

/**
 * Booking success / confirmation page. Shows the completed order (booking id, ticket, price,
 * purchase time). Reads the order from the payment store, loading it by id on a direct visit.
 */
@Component({
  selector: 'app-booking-success',
  standalone: true,
  imports: [
    RouterLink,
    CurrencyPipe,
    DatePipe,
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatToolbarModule,
    LoadingSpinner,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './booking-success.html',
  styleUrl: './booking.scss',
})
export class BookingSuccess implements OnInit {
  private readonly store = inject(Store);
  private readonly route = inject(ActivatedRoute);

  protected readonly order = this.store.selectSignal(selectOrder);
  protected readonly loading = this.store.selectSignal(selectLoading);
  protected readonly error = this.store.selectSignal(selectError);

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    // Fetch only when we don't already hold this order (e.g. page refresh / deep link).
    if (id && this.order()?.orderId !== id) {
      this.store.dispatch(PaymentActions.loadOrder({ orderId: id }));
    }
  }
}
