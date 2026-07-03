import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Store } from '@ngrx/store';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatToolbarModule } from '@angular/material/toolbar';
import { CountdownTimer, LoadingSpinner, StatisticsCard } from 'shared-ui';
import { AdminActions } from '../../state/admin/admin.actions';
import { selectError, selectLoading, selectStats } from '../../state/admin/admin.feature';

/**
 * Admin dashboard (spec §3.4 / Phase 12). Shows live ticket statistics, revenue (total and by
 * type), and the active-reservations table. Refreshes automatically on realtime events via
 * `refreshOnRealtime$`; per-row countdowns tick locally against each reservation's `expiresAt`.
 */
@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    CurrencyPipe,
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatTableModule,
    MatToolbarModule,
    CountdownTimer,
    LoadingSpinner,
    StatisticsCard,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './admin-dashboard.html',
  styleUrl: './admin-dashboard.scss',
})
export class AdminDashboard implements OnInit {
  private readonly store = inject(Store);

  protected readonly stats = this.store.selectSignal(selectStats);
  protected readonly loading = this.store.selectSignal(selectLoading);
  protected readonly error = this.store.selectSignal(selectError);

  protected readonly revenueColumns = ['name', 'sold', 'reserved', 'remaining', 'revenue'];

  protected readonly reservationColumns = [
    'reservationId',
    'ticketTypeName',
    'quantity',
    'expiresAt',
    'status',
  ];

  ngOnInit(): void {
    this.store.dispatch(AdminActions.loadDashboard());
  }

  protected reload(): void {
    this.store.dispatch(AdminActions.loadDashboard());
  }
}
