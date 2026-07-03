import { EventSummary } from '../../core/models/event.models';
import { EventActions } from './event.actions';
import {
  eventReducer,
  initialEventState,
  selectBookingStatus,
  selectRemainingTickets,
  selectTicketTypes,
} from './event.feature';

const sampleEvent: EventSummary = {
  title: 'Concert',
  description: 'Desc',
  venue: 'Arena',
  saleStartTimeUtc: '2026-06-01T00:00:00Z',
  bookingStatus: 'OnSale',
  totalTickets: 500,
  remainingTickets: 480,
  ticketTypes: [
    { id: 'a', name: 'VIP', price: 2000000, totalQuantity: 100, remainingQuantity: 90 },
    { id: 'b', name: 'Standard', price: 700000, totalQuantity: 250, remainingQuantity: 250 },
  ],
};

describe('eventReducer', () => {
  it('sets loading and clears error on loadEvent', () => {
    const state = eventReducer(
      { ...initialEventState, error: 'old' },
      EventActions.loadEvent(),
    );
    expect(state.loading).toBe(true);
    expect(state.error).toBeNull();
  });

  it('stores event and clears loading on success', () => {
    const state = eventReducer(
      { ...initialEventState, loading: true },
      EventActions.loadEventSuccess({ event: sampleEvent }),
    );
    expect(state.loading).toBe(false);
    expect(state.event).toEqual(sampleEvent);
  });

  it('stores error and clears loading on failure', () => {
    const state = eventReducer(
      { ...initialEventState, loading: true },
      EventActions.loadEventFailure({ error: 'boom' }),
    );
    expect(state.loading).toBe(false);
    expect(state.error).toBe('boom');
  });

  it('patches remaining inventory and total on inventoryUpdated', () => {
    const state = eventReducer(
      { ...initialEventState, event: sampleEvent },
      EventActions.inventoryUpdated({ ticketTypeId: 'a', remainingQuantity: 80 }),
    );

    const vip = state.event!.ticketTypes.find((t) => t.id === 'a');
    expect(vip!.remainingQuantity).toBe(80);
    // Total recomputed: 80 (VIP) + 250 (Standard) = 330.
    expect(state.event!.remainingTickets).toBe(330);
  });

  it('ignores inventoryUpdated when no event is loaded', () => {
    const state = eventReducer(
      initialEventState,
      EventActions.inventoryUpdated({ ticketTypeId: 'a', remainingQuantity: 80 }),
    );
    expect(state.event).toBeNull();
  });
});

describe('event selectors', () => {
  const rootState = { event: { ...initialEventState, event: sampleEvent } };

  it('selectTicketTypes returns the ticket types', () => {
    expect(selectTicketTypes(rootState)).toEqual(sampleEvent.ticketTypes);
  });

  it('selectRemainingTickets returns the remaining count', () => {
    expect(selectRemainingTickets(rootState)).toBe(480);
  });

  it('selectBookingStatus returns the booking status', () => {
    expect(selectBookingStatus(rootState)).toBe('OnSale');
  });

  it('selectors return safe defaults when no event is loaded', () => {
    const empty = { event: initialEventState };
    expect(selectTicketTypes(empty)).toEqual([]);
    expect(selectRemainingTickets(empty)).toBe(0);
    expect(selectBookingStatus(empty)).toBeNull();
  });
});
