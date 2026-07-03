import { createFeature, createReducer, on } from '@ngrx/store';
import { Order } from '../../core/models/payment.models';
import { PaymentActions } from './payment.actions';

export interface PaymentState {
  order: Order | null;
  loading: boolean;
  error: string | null;
}

export const initialPaymentState: PaymentState = {
  order: null,
  loading: false,
  error: null,
};

export const paymentFeature = createFeature({
  name: 'payment',
  reducer: createReducer(
    initialPaymentState,
    on(
      PaymentActions.pay,
      PaymentActions.loadOrder,
      (state): PaymentState => ({ ...state, loading: true, error: null }),
    ),
    on(
      PaymentActions.paySuccess,
      PaymentActions.loadOrderSuccess,
      (state, { order }): PaymentState => ({ ...state, order, loading: false, error: null }),
    ),
    on(
      PaymentActions.payFailure,
      PaymentActions.loadOrderFailure,
      (state, { error }): PaymentState => ({ ...state, loading: false, error }),
    ),
    on(PaymentActions.clearPayment, (): PaymentState => initialPaymentState),
  ),
});

export const {
  name: paymentFeatureKey,
  reducer: paymentReducer,
  selectPaymentState,
  selectOrder,
  selectLoading,
  selectError,
} = paymentFeature;
