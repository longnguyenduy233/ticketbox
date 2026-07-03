import { createActionGroup, emptyProps } from '@ngrx/store';

export const RealtimeActions = createActionGroup({
  source: 'Realtime',
  events: {
    // Reflect the SignalR connection lifecycle for an optional live/offline indicator.
    Connected: emptyProps(),
    Reconnecting: emptyProps(),
    Disconnected: emptyProps(),
  },
});
