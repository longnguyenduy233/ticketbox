import { EventActions } from '../event/event.actions';
import { RealtimeActions } from './realtime.actions';
import {
  MAX_REALTIME_EVENTS,
  RealtimeState,
  initialRealtimeState,
  realtimeReducer,
  selectEvents,
  selectStatus,
} from './realtime.feature';

const connected: RealtimeState = { status: 'connected', events: [] };

describe('realtimeReducer', () => {
  it('sets status to connected', () => {
    const state = realtimeReducer(initialRealtimeState, RealtimeActions.connected());
    expect(state.status).toBe('connected');
  });

  it('sets status to reconnecting', () => {
    const state = realtimeReducer(connected, RealtimeActions.reconnecting());
    expect(state.status).toBe('reconnecting');
  });

  it('sets status to disconnected', () => {
    const state = realtimeReducer(connected, RealtimeActions.disconnected());
    expect(state.status).toBe('disconnected');
  });
});

describe('realtime event history', () => {
  it('records inbound events of each kind', () => {
    let state = realtimeReducer(
      initialRealtimeState,
      EventActions.inventoryUpdated({ ticketTypeId: 't1', remainingQuantity: 5 }),
    );
    state = realtimeReducer(state, RealtimeActions.ticketSold({ ticketTypeId: 't1', soldQuantity: 2 }));
    state = realtimeReducer(state, RealtimeActions.reservationExpired({ reservationId: 'r1' }));

    expect(state.events.map((e) => e.kind)).toEqual([
      'TicketInventoryUpdated',
      'TicketSold',
      'ReservationExpired',
    ]);
    expect(state.events[0].data).toEqual({ ticketTypeId: 't1', remainingQuantity: 5 });
  });

  it(`keeps at most ${MAX_REALTIME_EVENTS} events, discarding the oldest`, () => {
    let state: RealtimeState = initialRealtimeState;
    // Push more than the cap; each event carries a unique quantity so we can identify survivors.
    for (let i = 0; i < MAX_REALTIME_EVENTS + 50; i++) {
      state = realtimeReducer(
        state,
        RealtimeActions.ticketSold({ ticketTypeId: 't1', soldQuantity: i }),
      );
    }

    expect(state.events).toHaveLength(MAX_REALTIME_EVENTS);
    // Oldest (0..49) were dropped; the buffer starts at 50 and ends at the latest event.
    expect(state.events[0].data['soldQuantity']).toBe(50);
    expect(state.events[MAX_REALTIME_EVENTS - 1].data['soldQuantity']).toBe(
      MAX_REALTIME_EVENTS + 49,
    );
  });
});

describe('realtime selectors', () => {
  it('selectStatus returns the connection status', () => {
    expect(selectStatus({ realtime: connected })).toBe('connected');
  });

  it('selectEvents returns the event history', () => {
    expect(selectEvents({ realtime: connected })).toEqual([]);
  });
});
