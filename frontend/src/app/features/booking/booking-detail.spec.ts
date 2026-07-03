import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { BookingDetail } from './booking-detail';
import { Reservation } from '../../core/models/reservation.models';
import {
  selectCurrent,
  selectError,
  selectLoading,
} from '../../state/reservation/reservation.feature';
import {
  selectError as selectPaymentError,
  selectLoading as selectPaymentLoading,
} from '../../state/payment/payment.feature';

function makeReservation(overrides: Partial<Reservation> = {}): Reservation {
  return {
    reservationId: 'r1',
    userId: 'u1',
    ticketTypeId: 't1',
    ticketTypeName: 'VIP',
    quantity: 2,
    unitPrice: 2000000,
    totalPrice: 4000000,
    status: 'Reserved',
    reservedAt: new Date().toISOString(),
    expiresAt: new Date(Date.now() + 5 * 60 * 1000).toISOString(),
    ...overrides,
  };
}

function createComponent(reservation: Reservation, paymentLoading = false) {
  TestBed.configureTestingModule({
    imports: [BookingDetail],
    providers: [
      provideRouter([]),
      provideMockStore({
        selectors: [
          { selector: selectCurrent, value: reservation },
          { selector: selectLoading, value: false },
          { selector: selectError, value: null },
          { selector: selectPaymentLoading, value: paymentLoading },
          { selector: selectPaymentError, value: null },
        ],
      }),
      { provide: ActivatedRoute, useValue: { snapshot: { paramMap: { get: () => 'r1' } } } },
    ],
  });
  return TestBed.createComponent(BookingDetail);
}

function paymentButton(fixture: { nativeElement: HTMLElement }): HTMLButtonElement | null {
  return (fixture.nativeElement as HTMLElement).querySelector('mat-card-actions button');
}

function newBookingCta(fixture: { nativeElement: HTMLElement }): HTMLAnchorElement | null {
  return (fixture.nativeElement as HTMLElement).querySelector('mat-card-actions a');
}

describe('BookingDetail', () => {
  // overrideSelector mutates shared selector singletons; reset so overrides don't leak to other specs.
  afterEach(() => TestBed.inject(MockStore).resetSelectors());

  it('renders the countdown and enables payment for an active reservation', async () => {
    const fixture = createComponent(makeReservation());
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('tb-countdown-timer')).not.toBeNull();
    expect(paymentButton(fixture)?.disabled).toBe(false);
    expect(paymentButton(fixture)?.textContent).toContain('Proceed to payment');
  });

  it('shows a loading label and disables payment while paying (prevents duplicate submits)', async () => {
    const fixture = createComponent(makeReservation(), true);
    await fixture.whenStable();

    const button = paymentButton(fixture);
    expect(button?.disabled).toBe(true);
    expect(button?.textContent).toContain('Processing…');
  });

  it('replaces payment with a new-booking CTA when the reservation is already expired', async () => {
    const fixture = createComponent(makeReservation({ status: 'Expired' }));
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    expect(paymentButton(fixture)).toBeNull();
    expect(el.textContent).toContain('This reservation has expired.');
    expect(newBookingCta(fixture)?.getAttribute('href')).toBe('/booking');
  });

  it('shows the expired message and a new-booking CTA once the hold lapses', async () => {
    const fixture = createComponent(makeReservation({ expiresAt: new Date(Date.now() - 1000).toISOString() }));
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Reservation expired.');
    expect(el.textContent).toContain('This reservation has expired.');
    expect(paymentButton(fixture)).toBeNull();
    expect(newBookingCta(fixture)).not.toBeNull();
  });
});
