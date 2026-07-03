import { TestBed } from '@angular/core/testing';
import { provideMockActions } from '@ngrx/effects/testing';
import { Action } from '@ngrx/store';
import { Subject, of, throwError } from 'rxjs';
import { EventService } from '../../core/services/event.service';
import { EventSummary } from '../../core/models/event.models';
import { EventActions } from './event.actions';
import { loadEvent$ } from './event.effects';

const sampleEvent: EventSummary = {
  title: 'Concert',
  description: 'Desc',
  venue: 'Arena',
  saleStartTimeUtc: '2026-06-01T00:00:00Z',
  bookingStatus: 'OnSale',
  totalTickets: 500,
  remainingTickets: 500,
  ticketTypes: [],
};

function setup(serviceStub: Partial<EventService>) {
  const actions$ = new Subject<Action>();
  TestBed.configureTestingModule({
    providers: [
      provideMockActions(() => actions$),
      { provide: EventService, useValue: serviceStub },
    ],
  });
  const effect$ = TestBed.runInInjectionContext(() => loadEvent$());
  return { actions$, effect$ };
}

describe('loadEvent$', () => {
  it('maps a successful load to loadEventSuccess', () => {
    const { actions$, effect$ } = setup({ getEvent: () => of(sampleEvent) });
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(EventActions.loadEvent());

    expect(emitted).toEqual([EventActions.loadEventSuccess({ event: sampleEvent })]);
    sub.unsubscribe();
  });

  it('maps a failed load to loadEventFailure', () => {
    const { actions$, effect$ } = setup({
      getEvent: () => throwError(() => new Error('network down')),
    });
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(EventActions.loadEvent());

    expect(emitted).toEqual([EventActions.loadEventFailure({ error: 'network down' })]);
    sub.unsubscribe();
  });
});
