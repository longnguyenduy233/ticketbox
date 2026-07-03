import { Injectable } from '@angular/core';

const USER_ID_KEY = 'ticketbox.userId';

/**
 * Provides a stable per-browser user/session id. Absent real auth, this correlates a user's
 * reservation with their later payment. Persisted in localStorage so it survives reloads.
 */
@Injectable({ providedIn: 'root' })
export class SessionService {
  getUserId(): string {
    let id = localStorage.getItem(USER_ID_KEY);
    if (!id) {
      id = crypto.randomUUID();
      localStorage.setItem(USER_ID_KEY, id);
    }
    return id;
  }
}
