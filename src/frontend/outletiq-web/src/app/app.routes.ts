import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { authGuard, guestGuard } from '@core/auth/auth.guard';
import { AuthService } from '@core/auth/auth.service';
import { roleGuard } from '@core/auth/role.guard';
import { HEAD_OFFICE_ROLES, MANAGER_ROLES } from '@core/models';

/**
 * Every page is lazy-loaded with loadComponent / loadChildren, so the first
 * download contains only the shell and the login page.
 */
export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Sign in · OutletIQ',
    loadComponent: () => import('./features/login/login-page').then((m) => m.LoginPage),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    children: [
      {
        path: '',
        pathMatch: 'full',
        // A function redirect picks the home page by role: cashiers bill, everyone else analyses.
        redirectTo: () => (inject(AuthService).hasRole('Cashier') ? 'pos' : 'dashboard'),
      },
      {
        path: 'pos',
        title: 'POS · OutletIQ',
        loadComponent: () => import('./features/pos/pos-page').then((m) => m.PosPage),
      },
      {
        path: 'dashboard',
        title: 'Dashboard · OutletIQ',
        canActivate: [roleGuard],
        data: { roles: MANAGER_ROLES },
        loadComponent: () =>
          import('./features/dashboard/dashboard-page').then((m) => m.DashboardPage),
      },
      {
        path: 'bills',
        title: 'Bills · OutletIQ',
        loadComponent: () => import('./features/bills/bills-page').then((m) => m.BillsPage),
      },
      {
        path: 'stock',
        title: 'Stock · OutletIQ',
        loadComponent: () => import('./features/stock/stock-page').then((m) => m.StockPage),
      },
      {
        path: 'day-close',
        title: 'Day close · OutletIQ',
        canActivate: [roleGuard],
        data: { roles: MANAGER_ROLES },
        loadComponent: () =>
          import('./features/day-close/day-close-page').then((m) => m.DayClosePage),
      },
      {
        path: 'ai',
        title: 'AI assistant · OutletIQ',
        canActivate: [roleGuard],
        data: { roles: MANAGER_ROLES },
        loadComponent: () => import('./features/ai/ai-page').then((m) => m.AiPage),
      },
      {
        path: 'admin',
        loadChildren: () => import('./features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
      },
      {
        path: 'audit',
        title: 'Audit log · OutletIQ',
        canActivate: [roleGuard],
        data: { roles: HEAD_OFFICE_ROLES },
        loadComponent: () => import('./features/audit/audit-page').then((m) => m.AuditPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
