import { Routes } from '@angular/router';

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
