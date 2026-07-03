import { DashboardStats } from '../../core/models/admin.models';
import { AdminActions } from './admin.actions';
import {
  adminReducer,
  initialAdminState,
  selectError,
  selectLoading,
  selectStats,
} from './admin.feature';

const sampleStats: DashboardStats = {
  totalTickets: 350,
  remainingTickets: 342,
  reservedTickets: 2,
  soldTickets: 6,
  totalRevenue: 9400000,
  ticketTypes: [],
  activeReservations: [],
};

describe('adminReducer', () => {
  it('sets loading on loadDashboard while keeping the previous snapshot', () => {
    const state = adminReducer(
      { ...initialAdminState, stats: sampleStats },
      AdminActions.loadDashboard(),
    );
    expect(state.loading).toBe(true);
    // Existing stats stay visible during a live refresh (no flicker).
    expect(state.stats).toEqual(sampleStats);
  });

  it('stores stats and clears loading/error on success', () => {
    const state = adminReducer(
      { ...initialAdminState, loading: true, error: 'old' },
      AdminActions.loadDashboardSuccess({ stats: sampleStats }),
    );
    expect(state.loading).toBe(false);
    expect(state.error).toBeNull();
    expect(state.stats).toEqual(sampleStats);
  });

  it('stores the error and clears loading on failure', () => {
    const state = adminReducer(
      { ...initialAdminState, loading: true },
      AdminActions.loadDashboardFailure({ error: 'boom' }),
    );
    expect(state.loading).toBe(false);
    expect(state.error).toBe('boom');
  });
});

describe('admin selectors', () => {
  const rootState = { admin: { stats: sampleStats, loading: true, error: 'x' } };

  it('selectStats returns the stats', () => {
    expect(selectStats(rootState)).toEqual(sampleStats);
  });

  it('selectLoading returns the loading flag', () => {
    expect(selectLoading(rootState)).toBe(true);
  });

  it('selectError returns the error', () => {
    expect(selectError(rootState)).toBe('x');
  });
});
