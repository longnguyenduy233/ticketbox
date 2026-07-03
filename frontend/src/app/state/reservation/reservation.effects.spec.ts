import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideMockActions } from '@ngrx/effects/testing';
import { Action } from '@ngrx/store';
import { Subject, of, throwError } from 'rxjs';
import { Router } from '@angular/router';
import { ReservationService } from '../../core/services/reservation.service';
import { Reservation } from '../../core/models/reservation.models';
import { ReservationActions } from './reservation.actions';
import { loadReservation$, reserve$, reserveSuccessRedirect$ } from './reservation.effects';

const sampleReservation: Reservation = {
  reservationId: 'r1',
  userId: 'u1',
  ticketTypeId: 't1',
  ticketTypeName: 'VIP',
  quantity: 2,
  unitPrice: 2000000,
  totalPrice: 4000000,
  status: 'Reserved',
  reservedAt: '2026-06-01T00:00:00Z',
  expiresAt: '2026-06-01T00:05:00Z',
};

function setup(serviceStub: Partial<ReservationService>, routerStub?: Partial<Router>) {
  const actions$ = new Subject<Action>();
  TestBed.configureTestingModule({
    providers: [
      provideMockActions(() => actions$),
      { provide: ReservationService, useValue: serviceStub },
      { provide: Router, useValue: routerStub ?? { navigate: () => Promise.resolve(true) } },
    ],
  });
  return { actions$ };
}

describe('reserve$', () => {
  it('maps a successful reserve to reserveSuccess', () => {
    const { actions$ } = setup({ reserve: () => of(sampleReservation) });
    const effect$ = TestBed.runInInjectionContext(() => reserve$());
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(ReservationActions.reserve({ request: { ticketTypeId: 't1', quantity: 2 } }));

    expect(emitted).toEqual([
      ReservationActions.reserveSuccess({ reservation: sampleReservation }),
    ]);
    sub.unsubscribe();
  });

  it('surfaces the server message on failure', () => {
    const error = new HttpErrorResponse({ status: 409, error: { message: 'Tickets Sold Out.' } });
    const { actions$ } = setup({ reserve: () => throwError(() => error) });
    const effect$ = TestBed.runInInjectionContext(() => reserve$());
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(ReservationActions.reserve({ request: { ticketTypeId: 't1', quantity: 2 } }));

    expect(emitted).toEqual([ReservationActions.reserveFailure({ error: 'Tickets Sold Out.' })]);
    sub.unsubscribe();
  });
});

describe('loadReservation$', () => {
  it('maps a successful load to loadReservationSuccess', () => {
    const { actions$ } = setup({ getById: () => of(sampleReservation) });
    const effect$ = TestBed.runInInjectionContext(() => loadReservation$());
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(ReservationActions.loadReservation({ reservationId: 'r1' }));

    expect(emitted).toEqual([
      ReservationActions.loadReservationSuccess({ reservation: sampleReservation }),
    ]);
    sub.unsubscribe();
  });
});

describe('reserveSuccessRedirect$', () => {
  it('navigates to the reservation detail on success', () => {
    const navigate = vi.fn().mockResolvedValue(true);
    const { actions$ } = setup({}, { navigate } as unknown as Partial<Router>);
    const effect$ = TestBed.runInInjectionContext(() => reserveSuccessRedirect$());
    const sub = effect$.subscribe();

    actions$.next(ReservationActions.reserveSuccess({ reservation: sampleReservation }));

    expect(navigate).toHaveBeenCalledWith(['/booking', 'r1']);
    sub.unsubscribe();
  });
});
