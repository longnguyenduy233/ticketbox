import {
  ApplicationConfig,
  inject,
  isDevMode,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { provideState, provideStore } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { provideStoreDevtools } from '@ngrx/store-devtools';

import { routes } from './app.routes';
import { metaReducers, ROOT_REDUCERS } from './store';
import { eventFeature } from './state/event/event.feature';
import * as eventEffects from './state/event/event.effects';
import { reservationFeature } from './state/reservation/reservation.feature';
import * as reservationEffects from './state/reservation/reservation.effects';
import { paymentFeature } from './state/payment/payment.feature';
import * as paymentEffects from './state/payment/payment.effects';
import { realtimeFeature } from './state/realtime/realtime.feature';
import { RealtimeService } from './core/services/realtime.service';
import { errorNotificationInterceptor } from './core/interceptors/error-notification.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // Lazy-loaded animations keep the initial bundle small while enabling Material animations.
    provideAnimationsAsync(),
    provideHttpClient(withFetch(), withInterceptors([errorNotificationInterceptor])),

    // NgRx: root store + shared feature slices. Event and reservation state is app-wide
    // (used across the home and booking pages), so they are registered here.
    provideStore(ROOT_REDUCERS, { metaReducers }),
    provideState(eventFeature),
    provideState(reservationFeature),
    provideState(paymentFeature),
    provideState(realtimeFeature),
    provideEffects(eventEffects, reservationEffects, paymentEffects),

    // Open the realtime inventory connection once at bootstrap (fire-and-forget).
    provideAppInitializer(() => inject(RealtimeService).start()),
    provideStoreDevtools({
      maxAge: 25,
      logOnly: !isDevMode(),
      connectInZone: true,
    }),
  ],
};
