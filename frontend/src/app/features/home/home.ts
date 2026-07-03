import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Store } from '@ngrx/store';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatChipsModule } from '@angular/material/chips';
import { LoadingSpinner, TicketCard } from 'shared-ui';
import { EventActions } from '../../state/event/event.actions';
import {
  selectBookingStatus,
  selectError,
  selectEvent,
  selectLoading,
  selectRemainingTickets,
  selectTicketTypes,
} from '../../state/event/event.feature';
import { TicketTypeSummary } from '../../core/models/event.models';

/**
 * Landing page: shows concert info, live remaining inventory, and a ticket card per category.
 * Reads state via signal selectors (the app is zoneless) and dispatches loadEvent on init.
 */
@Component({
  selector: 'app-home',
  standalone: true,
  imports: [RouterLink, MatButtonModule, MatToolbarModule, MatChipsModule, LoadingSpinner, TicketCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home implements OnInit {
  private readonly store = inject(Store);
  private readonly router = inject(Router);

  protected readonly event = this.store.selectSignal(selectEvent);
  protected readonly ticketTypes = this.store.selectSignal(selectTicketTypes);
  protected readonly remainingTickets = this.store.selectSignal(selectRemainingTickets);
  protected readonly bookingStatus = this.store.selectSignal(selectBookingStatus);
  protected readonly loading = this.store.selectSignal(selectLoading);
  protected readonly error = this.store.selectSignal(selectError);

  ngOnInit(): void {
    this.store.dispatch(EventActions.loadEvent());
  }

  protected isSaleClosed(): boolean {
    return this.bookingStatus() !== 'OnSale';
  }

  protected onBuy(ticketType: TicketTypeSummary): void {
    // Carry the chosen category to the booking page so it starts preselected.
    void this.router.navigate(['/booking'], {
      queryParams: { ticketTypeId: ticketType.id },
    });
  }

  protected reload(): void {
    this.store.dispatch(EventActions.loadEvent());
  }
}
