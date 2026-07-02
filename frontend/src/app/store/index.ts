import { ActionReducerMap, MetaReducer } from '@ngrx/store';
import { isDevMode } from '@angular/core';

/**
 * Root application state. Feature slices (event, reservation, payment, dashboard, websocket)
 * are registered with `provideState`/`provideEffects` as their features are built out.
 */
export interface AppState {}

export const ROOT_REDUCERS: ActionReducerMap<AppState> = {};

// Root-level meta-reducers (e.g. dev logging) can be added here. Empty in production.
export const metaReducers: MetaReducer<AppState>[] = isDevMode() ? [] : [];
