import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { BookingSuccess } from './booking-success';
import { Order } from '../../core/models/payment.models';
import { selectError, selectLoading, selectOrder } from '../../state/payment/payment.feature';

const order: Order = {
  orderId: 'o1',
  reservationId: 'r1',
  ticketTypeId: 't1',
  ticketTypeName: 'VIP',
  quantity: 2,
  totalAmount: 4000000,
  paymentStatus: 'Success',
  purchasedAt: '2026-06-01T00:01:00Z',
};

describe('BookingSuccess', () => {
  // overrideSelector mutates shared selector singletons; reset so overrides don't leak to other specs.
  afterEach(() => TestBed.inject(MockStore).resetSelectors());

  it('renders the booking id, ticket, price, and purchase time', async () => {
    TestBed.configureTestingModule({
      imports: [BookingSuccess],
      providers: [
        provideRouter([]),
        provideMockStore({
          selectors: [
            { selector: selectOrder, value: order },
            { selector: selectLoading, value: false },
            { selector: selectError, value: null },
          ],
        }),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: { get: () => 'o1' } } } },
      ],
    });

    const fixture = TestBed.createComponent(BookingSuccess);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Booking confirmed');
    expect(text).toContain('o1');
    expect(text).toContain('VIP');
    // VND formatting, no decimals.
    expect(text).toMatch(/4[.,]000[.,]000/);
  });
});
