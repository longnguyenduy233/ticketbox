import { RealtimeActions } from './realtime.actions';
import { initialRealtimeState, realtimeReducer, selectStatus } from './realtime.feature';

describe('realtimeReducer', () => {
  it('sets status to connected', () => {
    const state = realtimeReducer(initialRealtimeState, RealtimeActions.connected());
    expect(state.status).toBe('connected');
  });

  it('sets status to reconnecting', () => {
    const state = realtimeReducer(
      { status: 'connected' },
      RealtimeActions.reconnecting(),
    );
    expect(state.status).toBe('reconnecting');
  });

  it('sets status to disconnected', () => {
    const state = realtimeReducer({ status: 'connected' }, RealtimeActions.disconnected());
    expect(state.status).toBe('disconnected');
  });
});

describe('realtime selectors', () => {
  it('selectStatus returns the connection status', () => {
    expect(selectStatus({ realtime: { status: 'connected' } })).toBe('connected');
  });
});
