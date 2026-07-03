import { createFeature, createReducer, on } from '@ngrx/store';
import { RealtimeActions } from './realtime.actions';

export type ConnectionStatus = 'connected' | 'reconnecting' | 'disconnected';

export interface RealtimeState {
  status: ConnectionStatus;
}

export const initialRealtimeState: RealtimeState = {
  status: 'disconnected',
};

export const realtimeFeature = createFeature({
  name: 'realtime',
  reducer: createReducer(
    initialRealtimeState,
    on(RealtimeActions.connected, (state): RealtimeState => ({ ...state, status: 'connected' })),
    on(RealtimeActions.reconnecting, (state): RealtimeState => ({ ...state, status: 'reconnecting' })),
    on(RealtimeActions.disconnected, (state): RealtimeState => ({ ...state, status: 'disconnected' })),
  ),
});

export const {
  name: realtimeFeatureKey,
  reducer: realtimeReducer,
  selectRealtimeState,
  selectStatus,
} = realtimeFeature;
