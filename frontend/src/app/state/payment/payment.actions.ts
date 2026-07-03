import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { CreatePaymentRequest, Order } from '../../core/models/payment.models';

export const PaymentActions = createActionGroup({
  source: 'Payment',
  events: {
    Pay: props<{ request: CreatePaymentRequest }>(),
    'Pay Success': props<{ order: Order }>(),
    'Pay Failure': props<{ error: string }>(),

    // Load a completed order (e.g. when landing directly on the success page).
    'Load Order': props<{ orderId: string }>(),
    'Load Order Success': props<{ order: Order }>(),
    'Load Order Failure': props<{ error: string }>(),

    'Clear Payment': emptyProps(),
  },
});
