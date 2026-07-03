import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { EventSummary } from '../models/event.models';

/** Thin HTTP client for the Event API. */
@Injectable({ providedIn: 'root' })
export class EventService {
  private readonly http = inject(HttpClient);

  getEvent(): Observable<EventSummary> {
    return this.http.get<EventSummary>(`${environment.apiBaseUrl}/events`);
  }
}
