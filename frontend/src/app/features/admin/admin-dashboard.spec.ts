import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { AdminDashboard } from './admin-dashboard';
import { DashboardStats } from '../../core/models/admin.models';
import { selectError, selectLoading, selectStats } from '../../state/admin/admin.feature';

const stats: DashboardStats = {
  totalTickets: 350,
  remainingTickets: 342,
  reservedTickets: 2,
  soldTickets: 6,
  totalRevenue: 9400000,
  ticketTypes: [
    {
      ticketTypeId: 't1',
      name: 'VIP',
      price: 2000000,
      total: 100,
      remaining: 94,
      reserved: 2,
      sold: 4,
      revenue: 8000000,
    },
  ],
  activeReservations: [
    {
      reservationId: 'res-1',
      userId: 'u1',
      ticketTypeName: 'VIP',
      quantity: 2,
      status: 'Reserved',
      expiresAt: '2999-01-01T00:00:00Z',
    },
  ],
};

describe('AdminDashboard', () => {
  // overrideSelector mutates shared selector singletons; reset so overrides don't leak to other specs.
  afterEach(() => TestBed.inject(MockStore).resetSelectors());

  it('renders statistics, revenue by type, and active reservations', async () => {
    TestBed.configureTestingModule({
      imports: [AdminDashboard],
      providers: [
        provideRouter([]),
        provideMockStore({
          selectors: [
            { selector: selectStats, value: stats },
            { selector: selectLoading, value: false },
            { selector: selectError, value: null },
          ],
        }),
      ],
    });

    const fixture = TestBed.createComponent(AdminDashboard);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Dashboard');
    expect(text).toContain('Total tickets');
    // Revenue formatted as VND (no decimals).
    expect(text).toMatch(/9[.,]400[.,]000/);
    // Active reservation row shows the id and countdown.
    expect(text).toContain('res-1');
    expect(text).toContain('expires in');
  });

  it('shows the error message when loading fails', async () => {
    TestBed.configureTestingModule({
      imports: [AdminDashboard],
      providers: [
        provideRouter([]),
        provideMockStore({
          selectors: [
            { selector: selectStats, value: null },
            { selector: selectLoading, value: false },
            { selector: selectError, value: 'Failed to load dashboard.' },
          ],
        }),
      ],
    });

    const fixture = TestBed.createComponent(AdminDashboard);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Failed to load dashboard.');
  });
});
