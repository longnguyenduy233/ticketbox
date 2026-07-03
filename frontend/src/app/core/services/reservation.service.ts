import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Reservation, ReserveTicketRequest } from '../models/reservation.models';
import { SessionService } from './session.service';

@Injectable({ providedIn: 'root' })
export class ReservationService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(SessionService);

  reserve(request: ReserveTicketRequest): Observable<Reservation> {
    // Identify the caller so ownership can be verified at payment time.
    const headers = new HttpHeaders({ 'X-User-Id': this.session.getUserId() });
    return this.http.post<Reservation>(`${environment.apiBaseUrl}/reservations`, request, {
      headers,
    });
  }

  getById(reservationId: string): Observable<Reservation> {
    return this.http.get<Reservation>(`${environment.apiBaseUrl}/reservations/${reservationId}`);
  }
}
