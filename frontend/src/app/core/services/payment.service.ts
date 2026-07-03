import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreatePaymentRequest, Order } from '../models/payment.models';
import { SessionService } from './session.service';

@Injectable({ providedIn: 'root' })
export class PaymentService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(SessionService);

  pay(request: CreatePaymentRequest): Observable<Order> {
    // Same user id used at reservation time so the server can verify ownership.
    const headers = new HttpHeaders({ 'X-User-Id': this.session.getUserId() });
    return this.http.post<Order>(`${environment.apiBaseUrl}/payments`, request, { headers });
  }

  getById(orderId: string): Observable<Order> {
    return this.http.get<Order>(`${environment.apiBaseUrl}/payments/${orderId}`);
  }
}
