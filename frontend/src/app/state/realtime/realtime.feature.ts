import { createFeature, createReducer, on } from '@ngrx/store';
import { EventActions } from '../event/event.actions';
import { RealtimeActions } from './realtime.actions';

export type ConnectionStatus = 'connected' | 'reconnecting' | 'disconnected';

export type RealtimeEventKind =
  | 'TicketInventoryUpdated'
  | 'TicketSold'
  | 'ReservationExpired';

/** A single event pushed from the SignalR hub, kept for a bounded live activity log. */
export interface RealtimeEvent {
  kind: RealtimeEventKind;
  receivedAt: number;
  data: Record<string, unknown>;
}

// Cap on retained events (spec Phase 13). Bounding the buffer keeps memory stable across long
// sessions where thousands of updates may stream in.
export const MAX_REALTIME_EVENTS = 100;

export interface RealtimeState {
  status: ConnectionStatus;
  events: RealtimeEvent[];
}

export const initialRealtimeState: RealtimeState = {
  status: 'disconnected',
  events: [],
};

// Append an event and keep only the most recent MAX_REALTIME_EVENTS (oldest are discarded).
function recordEvent(state: RealtimeState, event: RealtimeEvent): RealtimeState {
  return { ...state, events: [...state.events, event].slice(-MAX_REALTIME_EVENTS) };
}

export const realtimeFeature = createFeature({
  name: 'realtime',
  reducer: createReducer(
    initialRealtimeState,
    on(RealtimeActions.connected, (state): RealtimeState => ({ ...state, status: 'connected' })),
    on(RealtimeActions.reconnecting, (state): RealtimeState => ({ ...state, status: 'reconnecting' })),
    on(RealtimeActions.disconnected, (state): RealtimeState => ({ ...state, status: 'disconnected' })),

    // Record inbound hub events into the bounded history log.
    on(EventActions.inventoryUpdated, (state, { ticketTypeId, remainingQuantity }) =>
      recordEvent(state, {
        kind: 'TicketInventoryUpdated',
        receivedAt: Date.now(),
        data: { ticketTypeId, remainingQuantity },
      }),
    ),
    on(RealtimeActions.ticketSold, (state, { ticketTypeId, soldQuantity }) =>
      recordEvent(state, {
        kind: 'TicketSold',
        receivedAt: Date.now(),
        data: { ticketTypeId, soldQuantity },
      }),
    ),
    on(RealtimeActions.reservationExpired, (state, { reservationId }) =>
      recordEvent(state, {
        kind: 'ReservationExpired',
        receivedAt: Date.now(),
        data: { reservationId },
      }),
    ),
  ),
});

export const {
  name: realtimeFeatureKey,
  reducer: realtimeReducer,
  selectRealtimeState,
  selectStatus,
  selectEvents,
} = realtimeFeature;
