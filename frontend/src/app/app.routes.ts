import { Routes } from '@angular/router';
import { provideState } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { eventFeature } from './state/event/event.feature';
import * as eventEffects from './state/event/event.effects';

export const routes: Routes = [
  {
    path: '',
    // Lazy-loaded landing page. The event feature store/effects are scoped to this route.
    loadComponent: () => import('./features/home/home').then((m) => m.Home),
    providers: [provideState(eventFeature), provideEffects(eventEffects)],
  },
];
