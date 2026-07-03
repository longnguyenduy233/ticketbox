import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideMockActions } from '@ngrx/effects/testing';
import { Action } from '@ngrx/store';
import { Subject, of, throwError } from 'rxjs';
import { AdminService } from '../../core/services/admin.service';
import { DashboardStats } from '../../core/models/admin.models';
import { EventActions } from '../event/event.actions';
import { RealtimeActions } from '../realtime/realtime.actions';
import { AdminActions } from './admin.actions';
import { loadDashboard$, refreshOnRealtime$ } from './admin.effects';

const sampleStats: DashboardStats = {
  totalTickets: 350,
  remainingTickets: 342,
  reservedTickets: 2,
  soldTickets: 6,
  totalRevenue: 9400000,
  ticketTypes: [],
  activeReservations: [],
};

function setup(serviceStub: Partial<AdminService>) {
  const actions$ = new Subject<Action>();
  TestBed.configureTestingModule({
    providers: [
      provideMockActions(() => actions$),
      { provide: AdminService, useValue: serviceStub },
    ],
  });
  return { actions$ };
}

describe('loadDashboard$', () => {
  it('maps a successful load to loadDashboardSuccess', () => {
    const { actions$ } = setup({ getDashboard: () => of(sampleStats) });
    const effect$ = TestBed.runInInjectionContext(() => loadDashboard$());
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(AdminActions.loadDashboard());

    expect(emitted).toEqual([AdminActions.loadDashboardSuccess({ stats: sampleStats })]);
    sub.unsubscribe();
  });

  it('surfaces an error message on failure', () => {
    const error = new HttpErrorResponse({ status: 500 });
    const { actions$ } = setup({ getDashboard: () => throwError(() => error) });
    const effect$ = TestBed.runInInjectionContext(() => loadDashboard$());
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(AdminActions.loadDashboard());

    expect(emitted).toEqual([
      AdminActions.loadDashboardFailure({ error: 'Failed to load dashboard.' }),
    ]);
    sub.unsubscribe();
  });
});

describe('refreshOnRealtime$', () => {
  it('debounces realtime events into a single loadDashboard', () => {
    vi.useFakeTimers();
    try {
      const { actions$ } = setup({});
      const effect$ = TestBed.runInInjectionContext(() => refreshOnRealtime$());
      const emitted: Action[] = [];
      const sub = effect$.subscribe((a) => emitted.push(a));

      actions$.next(EventActions.inventoryUpdated({ ticketTypeId: 't1', remainingQuantity: 5 }));
      actions$.next(RealtimeActions.ticketSold({ ticketTypeId: 't1', soldQuantity: 2 }));
      actions$.next(RealtimeActions.reservationExpired({ reservationId: 'r1' }));
      vi.advanceTimersByTime(400);

      expect(emitted).toEqual([AdminActions.loadDashboard()]);
      sub.unsubscribe();
    } finally {
      vi.useRealTimers();
    }
  });
});
