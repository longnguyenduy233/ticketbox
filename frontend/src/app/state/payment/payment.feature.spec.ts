import { Order } from '../../core/models/payment.models';
import { PaymentActions } from './payment.actions';
import {
  initialPaymentState,
  paymentReducer,
  selectError,
  selectLoading,
  selectOrder,
} from './payment.feature';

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

describe('paymentReducer', () => {
  it('sets loading and clears error on pay', () => {
    const state = paymentReducer(
      { ...initialPaymentState, error: 'old' },
      PaymentActions.pay({ request: { reservationId: 'r1' } }),
    );
    expect(state.loading).toBe(true);
    expect(state.error).toBeNull();
  });

  it('stores the order and clears loading on paySuccess', () => {
    const state = paymentReducer(
      { ...initialPaymentState, loading: true },
      PaymentActions.paySuccess({ order: sampleOrder }),
    );
    expect(state.loading).toBe(false);
    expect(state.order).toEqual(sampleOrder);
  });

  it('stores the error and clears loading on payFailure', () => {
    const state = paymentReducer(
      { ...initialPaymentState, loading: true },
      PaymentActions.payFailure({ error: 'expired' }),
    );
    expect(state.loading).toBe(false);
    expect(state.error).toBe('expired');
  });

  it('resets to initial state on clearPayment', () => {
    const state = paymentReducer(
      { order: sampleOrder, loading: false, error: null },
      PaymentActions.clearPayment(),
    );
    expect(state).toEqual(initialPaymentState);
  });
});

describe('payment selectors', () => {
  const rootState = { payment: { order: sampleOrder, loading: true, error: 'x' } };

  it('selectOrder returns the order', () => {
    expect(selectOrder(rootState)).toEqual(sampleOrder);
  });

  it('selectLoading returns the loading flag', () => {
    expect(selectLoading(rootState)).toBe(true);
  });

  it('selectError returns the error', () => {
    expect(selectError(rootState)).toBe('x');
  });
});
