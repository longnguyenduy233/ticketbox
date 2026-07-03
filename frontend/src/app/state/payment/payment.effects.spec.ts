import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideMockActions } from '@ngrx/effects/testing';
import { Action } from '@ngrx/store';
import { Subject, of, throwError } from 'rxjs';
import { Router } from '@angular/router';
import { PaymentService } from '../../core/services/payment.service';
import { Order } from '../../core/models/payment.models';
import { PaymentActions } from './payment.actions';
import { loadOrder$, pay$, paySuccessRedirect$ } from './payment.effects';

const sampleOrder: Order = {
  orderId: 'o1',
  reservationId: 'r1',
  ticketTypeId: 't1',
  ticketTypeName: 'VIP',
  quantity: 2,
  totalAmount: 4000000,
  paymentStatus: 'Success',
  purchasedAt: '2026-06-01T00:01:00Z',
};

function setup(serviceStub: Partial<PaymentService>, routerStub?: Partial<Router>) {
  const actions$ = new Subject<Action>();
  TestBed.configureTestingModule({
    providers: [
      provideMockActions(() => actions$),
      { provide: PaymentService, useValue: serviceStub },
      { provide: Router, useValue: routerStub ?? { navigate: () => Promise.resolve(true) } },
    ],
  });
  return { actions$ };
}

describe('pay$', () => {
  it('maps a successful payment to paySuccess', () => {
    const { actions$ } = setup({ pay: () => of(sampleOrder) });
    const effect$ = TestBed.runInInjectionContext(() => pay$());
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(PaymentActions.pay({ request: { reservationId: 'r1' } }));

    expect(emitted).toEqual([PaymentActions.paySuccess({ order: sampleOrder })]);
    sub.unsubscribe();
  });

  it('surfaces the server message on failure', () => {
    const error = new HttpErrorResponse({ status: 409, error: { message: 'This reservation has expired.' } });
    const { actions$ } = setup({ pay: () => throwError(() => error) });
    const effect$ = TestBed.runInInjectionContext(() => pay$());
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(PaymentActions.pay({ request: { reservationId: 'r1' } }));

    expect(emitted).toEqual([
      PaymentActions.payFailure({ error: 'This reservation has expired.' }),
    ]);
    sub.unsubscribe();
  });
});

describe('loadOrder$', () => {
  it('maps a successful load to loadOrderSuccess', () => {
    const { actions$ } = setup({ getById: () => of(sampleOrder) });
    const effect$ = TestBed.runInInjectionContext(() => loadOrder$());
    const emitted: Action[] = [];
    const sub = effect$.subscribe((a) => emitted.push(a));

    actions$.next(PaymentActions.loadOrder({ orderId: 'o1' }));

    expect(emitted).toEqual([PaymentActions.loadOrderSuccess({ order: sampleOrder })]);
    sub.unsubscribe();
  });
});

describe('paySuccessRedirect$', () => {
  it('navigates to the booking success page on success', () => {
    const navigate = vi.fn().mockResolvedValue(true);
    const { actions$ } = setup({}, { navigate } as unknown as Partial<Router>);
    const effect$ = TestBed.runInInjectionContext(() => paySuccessRedirect$());
    const sub = effect$.subscribe();

    actions$.next(PaymentActions.paySuccess({ order: sampleOrder }));

    expect(navigate).toHaveBeenCalledWith(['/booking/success', 'o1']);
    sub.unsubscribe();
  });
});
