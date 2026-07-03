import { Routes } from '@angular/router';
import { provideState } from '@ngrx/store';
import { provideEffects } from '@ngrx/effects';
import { adminFeature } from './state/admin/admin.feature';
import * as adminEffects from './state/admin/admin.effects';

export const routes: Routes = [
  {
    path: '',
    // Lazy-loaded landing page.
    loadComponent: () => import('./features/home/home').then((m) => m.Home),
  },
  {
    path: 'booking',
    // Ticket selection + reservation summary.
    loadComponent: () => import('./features/booking/booking').then((m) => m.Booking),
  },
  {
    path: 'admin',
    // Admin dashboard; state + effects are lazy-loaded with the route to keep them out of the main bundle.
    loadComponent: () =>
      import('./features/admin/admin-dashboard').then((m) => m.AdminDashboard),
    providers: [provideState(adminFeature), provideEffects(adminEffects)],
  },
  {
    path: 'booking/success/:id',
    // Confirmation page for a completed order.
    loadComponent: () =>
      import('./features/booking/booking-success').then((m) => m.BookingSuccess),
  },
  {
    path: 'booking/:id',
    // Reservation detail / checkout for a created reservation.
    loadComponent: () =>
      import('./features/booking/booking-detail').then((m) => m.BookingDetail),
  },
  { path: '**', redirectTo: '' },
];
