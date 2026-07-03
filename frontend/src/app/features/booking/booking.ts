import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CurrencyPipe } from '@angular/common';
import { Store } from '@ngrx/store';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatToolbarModule } from '@angular/material/toolbar';
import { EventActions } from '../../state/event/event.actions';
import { selectBookingStatus, selectTicketTypes } from '../../state/event/event.feature';
import { ReservationActions } from '../../state/reservation/reservation.actions';
import {
  selectError,
  selectLoading,
} from '../../state/reservation/reservation.feature';

// Hard cap per reservation (kept in sync with the backend ReservationOptions default).
const MAX_PER_RESERVATION = 10;

/**
 * Booking selection screen: pick a ticket type and quantity (validated), see a live reservation
 * summary, and reserve. Reactive form values are projected to signals so the summary/validation
 * stay reactive in this zoneless app.
 */
@Component({
  selector: 'app-booking',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    CurrencyPipe,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatToolbarModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './booking.html',
  styleUrl: './booking.scss',
})
export class Booking implements OnInit {
  private readonly store = inject(Store);
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder);

  protected readonly ticketTypes = this.store.selectSignal(selectTicketTypes);
  protected readonly bookingStatus = this.store.selectSignal(selectBookingStatus);
  protected readonly reserving = this.store.selectSignal(selectLoading);
  protected readonly reserveError = this.store.selectSignal(selectError);

  protected readonly form = this.fb.nonNullable.group({
    ticketTypeId: ['', Validators.required],
    quantity: [1, [Validators.required, Validators.min(1)]],
  });

  // Project form values into a signal so computed summary/validation update reactively.
  protected readonly formValue = toSignal(this.form.valueChanges, {
    initialValue: this.form.getRawValue(),
  });

  protected readonly selectedTicket = computed(() => {
    const id = this.formValue().ticketTypeId;
    return this.ticketTypes().find((t) => t.id === id) ?? null;
  });

  // Upper bound is whichever is smaller: remaining inventory or the per-order cap.
  protected readonly maxQuantity = computed(() => {
    const ticket = this.selectedTicket();
    return ticket ? Math.min(ticket.remainingQuantity, MAX_PER_RESERVATION) : MAX_PER_RESERVATION;
  });

  protected readonly totalPrice = computed(() => {
    const ticket = this.selectedTicket();
    return ticket ? ticket.price * (this.formValue().quantity ?? 0) : 0;
  });

  protected readonly quantityError = computed(() => {
    const quantity = this.formValue().quantity;
    if (quantity == null || quantity < 1) {
      return 'Quantity must be at least 1.';
    }
    if (quantity > this.maxQuantity()) {
      return `Only ${this.maxQuantity()} available (max ${MAX_PER_RESERVATION} per order).`;
    }
    return null;
  });

  protected readonly saleClosed = computed(() => this.bookingStatus() !== 'OnSale');

  protected readonly canReserve = computed(
    () =>
      !this.saleClosed() &&
      this.selectedTicket() !== null &&
      this.quantityError() === null &&
      !this.reserving(),
  );

  ngOnInit(): void {
    // Ensure event/ticket data is available on direct navigation, and preselect from the query.
    this.store.dispatch(EventActions.loadEvent());
    this.store.dispatch(ReservationActions.clearReservation());

    const preselected = this.route.snapshot.queryParamMap.get('ticketTypeId');
    if (preselected) {
      this.form.controls.ticketTypeId.setValue(preselected);
    }
  }

  protected reserve(): void {
    const ticket = this.selectedTicket();
    if (!this.canReserve() || !ticket) {
      return;
    }

    // getRawValue returns the non-nullable, fully-typed values (unlike valueChanges).
    const { quantity } = this.form.getRawValue();
    this.store.dispatch(
      ReservationActions.reserve({
        request: { ticketTypeId: ticket.id, quantity },
      }),
    );
  }
}
