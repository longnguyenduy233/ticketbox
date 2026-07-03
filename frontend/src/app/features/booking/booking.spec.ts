import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { Booking } from './booking';
import { TicketTypeSummary } from '../../core/models/event.models';
import { selectBookingStatus, selectTicketTypes } from '../../state/event/event.feature';
import { selectError, selectLoading } from '../../state/reservation/reservation.feature';

const ticketTypes: TicketTypeSummary[] = [
  { id: 'a', name: 'VIP', price: 2000000, totalQuantity: 100, remainingQuantity: 3 },
  { id: 'b', name: 'Standard', price: 700000, totalQuantity: 250, remainingQuantity: 250 },
];

interface CreateOptions {
  queryTicketTypeId?: string | null;
  loading?: boolean;
  error?: string | null;
}

function createComponent({ queryTicketTypeId = null, loading = false, error = null }: CreateOptions = {}) {
  TestBed.configureTestingModule({
    imports: [Booking],
    providers: [
      provideRouter([]),
      provideMockStore({
        selectors: [
          { selector: selectTicketTypes, value: ticketTypes },
          { selector: selectBookingStatus, value: 'OnSale' },
          { selector: selectLoading, value: loading },
          { selector: selectError, value: error },
        ],
      }),
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { queryParamMap: { get: () => queryTicketTypeId } } },
      },
    ],
  });
  return TestBed.createComponent(Booking);
}

function reserveButton(fixture: { nativeElement: HTMLElement }): HTMLButtonElement | null {
  return (fixture.nativeElement as HTMLElement).querySelector('button[type="submit"]');
}

describe('Booking', () => {
  // overrideSelector mutates shared selector singletons; reset so overrides don't leak to other specs.
  afterEach(() => TestBed.inject(MockStore).resetSelectors());

  it('computes the total price from the selected ticket and quantity', () => {
    const fixture = createComponent();
    const c = fixture.componentInstance as unknown as {
      form: { controls: { ticketTypeId: { setValue: (v: string) => void }; quantity: { setValue: (v: number) => void } } };
      totalPrice: () => number;
      canReserve: () => boolean;
    };

    c.form.controls.ticketTypeId.setValue('a');
    c.form.controls.quantity.setValue(2);

    expect(c.totalPrice()).toBe(4000000);
    expect(c.canReserve()).toBe(true);
  });

  it('flags an over-inventory quantity and blocks reserving', () => {
    const fixture = createComponent();
    const c = fixture.componentInstance as unknown as {
      form: { controls: { ticketTypeId: { setValue: (v: string) => void }; quantity: { setValue: (v: number) => void } } };
      quantityError: () => string | null;
      canReserve: () => boolean;
    };

    // VIP only has 3 remaining.
    c.form.controls.ticketTypeId.setValue('a');
    c.form.controls.quantity.setValue(5);

    expect(c.quantityError()).not.toBeNull();
    expect(c.canReserve()).toBe(false);
  });

  it('preselects the ticket type from the query parameter', () => {
    const fixture = createComponent({ queryTicketTypeId: 'b' });
    fixture.detectChanges();
    const c = fixture.componentInstance as unknown as {
      selectedTicket: () => TicketTypeSummary | null;
    };

    expect(c.selectedTicket()?.id).toBe('b');
  });

  it('shows a loading label and disables reserve while reserving (prevents duplicate submits)', async () => {
    const fixture = createComponent({ queryTicketTypeId: 'b', loading: true });
    await fixture.whenStable();

    const button = reserveButton(fixture);
    expect(button?.disabled).toBe(true);
    expect(button?.textContent).toContain('Reserving…');
  });

  it('displays a user-friendly API error message (e.g. sold out)', async () => {
    const fixture = createComponent({ error: 'Tickets Sold Out.' });
    await fixture.whenStable();

    const alert = (fixture.nativeElement as HTMLElement).querySelector('.booking__error');
    expect(alert?.textContent).toContain('Tickets Sold Out.');
  });
});
