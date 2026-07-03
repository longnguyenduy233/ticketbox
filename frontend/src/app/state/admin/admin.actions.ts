import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { DashboardStats } from '../../core/models/admin.models';

export const AdminActions = createActionGroup({
  source: 'Admin',
  events: {
    // (Re)load the dashboard snapshot; also dispatched on realtime events for live refresh.
    'Load Dashboard': emptyProps(),
    'Load Dashboard Success': props<{ stats: DashboardStats }>(),
    'Load Dashboard Failure': props<{ error: string }>(),
  },
});
