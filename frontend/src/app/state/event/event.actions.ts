import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { EventSummary } from '../../core/models/event.models';

export const EventActions = createActionGroup({
  source: 'Event',
  events: {
    // Dispatched by the page to (re)load event data.
    'Load Event': emptyProps(),
    'Load Event Success': props<{ event: EventSummary }>(),
    'Load Event Failure': props<{ error: string }>(),

    // Pushed from the realtime service when a ticket type's remaining inventory changes.
    'Inventory Updated': props<{ ticketTypeId: string; remainingQuantity: number }>(),
  },
});
