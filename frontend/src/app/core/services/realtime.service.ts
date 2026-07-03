import { Injectable, inject } from '@angular/core';
import { Store } from '@ngrx/store';
import {
  HubConnection,
  HubConnectionBuilder,
  LogLevel,
} from '@microsoft/signalr';
import { environment } from '../../../environments/environment';
import { EventActions } from '../../state/event/event.actions';
import { RealtimeActions } from '../../state/realtime/realtime.actions';

interface TicketInventoryUpdated {
  ticketTypeId: string;
  remainingQuantity: number;
}

interface TicketSold {
  ticketTypeId: string;
  soldQuantity: number;
}

interface ReservationExpired {
  reservationId: string;
}

/**
 * Real-time client (spec §10). Connects to the SignalR inventory hub with automatic reconnect and
 * translates pushed events into NgRx actions, so the UI updates live without a page refresh.
 */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly store = inject(Store);
  private connection?: HubConnection;

  start(): void {
    // Idempotent: only build/connect once for the app's lifetime.
    if (this.connection) {
      return;
    }

    this.connection = new HubConnectionBuilder()
      .withUrl(environment.inventoryHubUrl)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    this.registerHandlers(this.connection);
    this.registerLifecycle(this.connection);

    this.connection
      .start()
      .then(() => this.store.dispatch(RealtimeActions.connected()))
      .catch(() => this.store.dispatch(RealtimeActions.disconnected()));
  }

  private registerHandlers(connection: HubConnection): void {
    // Availability changed (reservation made or hold released) -> patch the event store.
    connection.on('TicketInventoryUpdated', (payload: TicketInventoryUpdated) => {
      this.store.dispatch(
        EventActions.inventoryUpdated({
          ticketTypeId: payload.ticketTypeId,
          remainingQuantity: payload.remainingQuantity,
        }),
      );
    });

    // Sold/expired drive the admin dashboard's live refresh (Phase 12).
    connection.on('TicketSold', (payload: TicketSold) => {
      this.store.dispatch(
        RealtimeActions.ticketSold({
          ticketTypeId: payload.ticketTypeId,
          soldQuantity: payload.soldQuantity,
        }),
      );
    });
    connection.on('ReservationExpired', (payload: ReservationExpired) => {
      this.store.dispatch(
        RealtimeActions.reservationExpired({ reservationId: payload.reservationId }),
      );
    });
  }

  private registerLifecycle(connection: HubConnection): void {
    connection.onreconnecting(() => this.store.dispatch(RealtimeActions.reconnecting()));
    connection.onreconnected(() => this.store.dispatch(RealtimeActions.connected()));
    connection.onclose(() => this.store.dispatch(RealtimeActions.disconnected()));
  }
}
