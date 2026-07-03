import { createFeature, createReducer, on } from '@ngrx/store';
import { DashboardStats } from '../../core/models/admin.models';
import { AdminActions } from './admin.actions';

export interface AdminState {
  stats: DashboardStats | null;
  loading: boolean;
  error: string | null;
}

export const initialAdminState: AdminState = {
  stats: null,
  loading: false,
  error: null,
};

export const adminFeature = createFeature({
  name: 'admin',
  reducer: createReducer(
    initialAdminState,
    // Keep the previous snapshot visible while a live refresh is in flight (avoids UI flicker).
    on(AdminActions.loadDashboard, (state): AdminState => ({ ...state, loading: true })),
    on(
      AdminActions.loadDashboardSuccess,
      (state, { stats }): AdminState => ({ ...state, stats, loading: false, error: null }),
    ),
    on(
      AdminActions.loadDashboardFailure,
      (state, { error }): AdminState => ({ ...state, loading: false, error }),
    ),
  ),
});

export const {
  name: adminFeatureKey,
  reducer: adminReducer,
  selectAdminState,
  selectStats,
  selectLoading,
  selectError,
} = adminFeature;
