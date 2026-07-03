import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { Home } from './home';
import { EventSummary } from '../../core/models/event.models';
import {
  selectBookingStatus,
  selectError,
  selectEvent,
  selectLoading,
  selectRemainingTickets,
  selectTicketTypes,
} from '../../state/event/event.feature';

const sampleEvent: EventSummary = {
  title: 'TicketBox Live Concert 2026',
  description: 'Desc',
  venue: 'Arena',
  saleStartTimeUtc: '2026-06-01T00:00:00Z',
  bookingStatus: 'OnSale',
  totalTickets: 500,
  remainingTickets: 500,
  ticketTypes: [
    { id: 'a', name: 'VIP', price: 2000000, totalQuantity: 100, remainingQuantity: 100 },
    { id: 'b', name: 'Premium', price: 1200000, totalQuantity: 150, remainingQuantity: 150 },
    { id: 'c', name: 'Standard', price: 700000, totalQuantity: 250, remainingQuantity: 250 },
  ],
};

describe('Home', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Home],
      providers: [
        provideRouter([]),
        provideMockStore({
          selectors: [
            { selector: selectEvent, value: sampleEvent },
            { selector: selectTicketTypes, value: sampleEvent.ticketTypes },
            { selector: selectRemainingTickets, value: sampleEvent.remainingTickets },
            { selector: selectBookingStatus, value: 'OnSale' },
            { selector: selectLoading, value: false },
            { selector: selectError, value: null },
          ],
        }),
      ],
    }).compileComponents();
  });

  // overrideSelector mutates shared selector singletons; reset so overrides don't leak to other specs.
  afterEach(() => TestBed.inject(MockStore).resetSelectors());

  it('renders the event title and a ticket card per type', async () => {
    const fixture = TestBed.createComponent(Home);
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('TicketBox Live Concert 2026');
    expect(el.querySelectorAll('tb-ticket-card').length).toBe(3);
  });
});
