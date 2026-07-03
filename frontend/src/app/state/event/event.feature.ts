import { createFeature, createReducer, createSelector, on } from '@ngrx/store';
import { EventSummary } from '../../core/models/event.models';
import { EventActions } from './event.actions';

export interface EventState {
  event: EventSummary | null;
  loading: boolean;
  error: string | null;
}

export const initialEventState: EventState = {
  event: null,
  loading: false,
  error: null,
};

export const eventFeature = createFeature({
  name: 'event',
  reducer: createReducer(
    initialEventState,
    // Reset error and flip the loading flag while a request is in flight.
    on(EventActions.loadEvent, (state): EventState => ({
      ...state,
      loading: true,
      error: null,
    })),
    on(EventActions.loadEventSuccess, (state, { event }): EventState => ({
      ...state,
      event,
      loading: false,
      error: null,
    })),
    on(EventActions.loadEventFailure, (state, { error }): EventState => ({
      ...state,
      loading: false,
      error,
    })),
    // Real-time inventory push: patch the affected ticket type and recompute the total remaining
    // so the home page reflects availability without a reload.
    on(EventActions.inventoryUpdated, (state, { ticketTypeId, remainingQuantity }): EventState => {
      if (!state.event) {
        return state;
      }

      const ticketTypes = state.event.ticketTypes.map((ticket) =>
        ticket.id === ticketTypeId ? { ...ticket, remainingQuantity } : ticket,
      );
      const remainingTickets = ticketTypes.reduce((sum, ticket) => sum + ticket.remainingQuantity, 0);

      return { ...state, event: { ...state.event, ticketTypes, remainingTickets } };
    }),
  ),
  // Domain-specific selectors derived from the generated base selectors.
  extraSelectors: ({ selectEvent }) => ({
    selectTicketTypes: createSelector(selectEvent, (event) => event?.ticketTypes ?? []),
    selectRemainingTickets: createSelector(selectEvent, (event) => event?.remainingTickets ?? 0),
    selectBookingStatus: createSelector(selectEvent, (event) => event?.bookingStatus ?? null),
  }),
});

export const {
  name: eventFeatureKey,
  reducer: eventReducer,
  selectEventState,
  selectEvent,
  selectLoading,
  selectError,
  selectTicketTypes,
  selectRemainingTickets,
  selectBookingStatus,
} = eventFeature;
